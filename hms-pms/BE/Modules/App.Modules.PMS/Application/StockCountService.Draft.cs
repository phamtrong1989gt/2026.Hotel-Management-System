using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần GHI MỘT GIAO DỊCH của <see cref="StockCountService"/>: K60 Lập phiếu, thao tác con của K60 (Lưu nháp · Thêm dòng · Thêm mọi sản phẩm · Bỏ dòng · Lấy lại tồn — quyền Edit, DEV CHỐT 5), K62 Xoá phiếu nháp.
/// Khuôn chung (R-12-04-35, 36, 38): hình dạng / tra <c>RequestId</c> → giao dịch { khoá S TimeSystem → khoá X StockCount → so ExpectedStatus + ExpectedUpdatedDate → phiếu Nháp → kiểm riêng (TRƯỚC mọi lần đổi) → ghi → nhật ký → CommandRequest OK };
/// lệch mốc ⇒ ERR-STATE lưu ở giao dịch riêng sau khi giao dịch ghi kết thúc.
/// </summary>
public partial class StockCountService
{
    /// <summary>Kết cục của giao dịch ghi: phản hồi (thành công / từ chối) hoặc phiếu lệch mốc (ERR-STATE, lưu sau).</summary>
    private sealed record DraftOutcome(APIResponse<StockCountSaveResultDTO>? Response, StockCount? Conflict);

    /// <summary>Thân riêng của một thao tác: nhận phiếu Nháp đã khoá + ngày hệ thống (có thể null); trả phản hồi (lỗi ⇒ KHÔNG được đổi gì trước đó).</summary>
    private delegate Task<APIResponse<StockCountSaveResultDTO>> DraftBody(StockCount count, DateTime? day);

    /// <inheritdoc />
    /// <remarks>[Rule] K60 (R-12-04-3, 5, 7, 8, 9, 37, 38): thứ tự kiểm theo api.yaml; KHÔNG ghi StockMovement. [Side-effect] INSERT phiếu (+ một dòng) + nhật ký CreateStockCount + CommandRequest OK.</remarks>
    public async Task<APIResponse<StockCountSaveResultDTO>> Create(CreateStockCountCommand model, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<StockCountSaveResultDTO>(requestId);
            if (shape is not null)
                return shape;
            var replay = await _guard.ReplayAsync<StockCountSaveResultDTO>(requestId, StockCountRules.MsgStateFallback, result => RebuildAsync(result, ct), ct);
            if (replay is not null)
                return replay;
            if (!StockTransferRules.TryParseBusinessDate(model.ExpectedDate, out var expectedDate))
                return Fail(StockTransferRules.CodeErrInput, StockTransferRules.MsgErrInput);

            var timeout = await LockTimeoutAsync(ct);
            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var locked = await _rowLock.LockSystemDateAsync(timeout, ct);
                if (locked is not { } current)
                    return Fail(StockTransferRules.CodeNoSystemDate, StockTransferRules.MsgNoSystemDate);
                var day = current.Date;
                if (day != expectedDate)
                    return DayChanged(expectedDate, day);

                if (model.WarehouseId is not > 0)
                    return Fail(StockCountRules.CodeInvalid, StockRules.MsgWarehouseRequired, nameof(model.WarehouseId));
                var warehouseId = model.WarehouseId.Value;
                var warehouse = await _warehouses.FirstOrDefaultAsync(x => x.Id == warehouseId, cancellationToken: ct);   // có phạm vi ⇒ kho khách sạn khác không thấy
                if (warehouse is not { IsActive: true })
                    return Fail(StockCountRules.CodeInvalid, StockRules.MsgWarehouseInvalid, nameof(model.WarehouseId));

                var reason = StockCountRules.Clean(model.Reason);
                if (reason is null)
                    return Fail(StockCountRules.CodeInvalid, StockCountRules.MsgReasonRequired, nameof(model.Reason));
                if (reason.Length > StockCountRules.ReasonMaxLength)
                    return Fail(StockCountRules.CodeInvalid, StockCountRules.MsgReasonTooLong, nameof(model.Reason));

                Product? product = null;
                if (model.ProductId is { } productId)
                {
                    product = productId > 0 ? await _products.FirstOrDefaultAsync(x => x.Id == productId, cancellationToken: ct) : null;
                    if (product is null)
                        return Fail(StockCountRules.CodeNotFound, ResponseMessages.NotFound, nameof(model.ProductId));
                    if (!product.UseWarehouse)
                        return Fail(StockCountRules.CodeInvalid, StockTransferRules.MsgProductNotTracked, nameof(model.ProductId));
                }

                var count = new StockCount
                {
                    WarehouseId = warehouse.Id, Status = EStockCountStatus.Draft, CountDate = day, Reason = reason,
                    CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId,
                };
                await _counts.AddAsync(count, ct);
                await _counts.SaveChangesAsync(ct);

                var result = Saved(count);
                if (product is not null)
                {
                    var stock = (await _movements.GetStockByWarehouseAsync(product.Id, [warehouse.Id], day, ct)).GetValueOrDefault(warehouse.Id);
                    await _lines.AddAsync(NewLine(count.Id, product, stock), ct);
                    await _lines.SaveChangesAsync(ct);
                    result.AddedCount = 1;
                }

                await _logService.AddLogAsync(count.Id, $"CreateStockCount: lập phiếu kiểm kê {count.Id} — kho {ChangeLogText.Quote(warehouse.Name)}, ngày đếm {StockTransferRules.FormatDate(day)}, lý do {ChangeLogText.Quote(reason, 200)}; Trạng thái: — → {EStockCountStatus.Draft.ToDisplayName()}"
                    + (product is null ? string.Empty : $"; thêm dòng sản phẩm {ChangeLogText.Quote(product.Name)} ({product.Code})"));
                result.SystemDate = day;
                await _guard.StoreOkAsync(requestId, Slim(result), ct);
                return APIResponseWith<StockCountSaveResultDTO>.StatusOk(result);
            }, IsolationLevel.ReadCommitted, ct);
        }
        catch (StockTransferLockTimeoutException ex)
        {
            _logger.LogWarning(ex, "Lập phiếu kiểm kê: chờ khoá quá hạn");
            return Fail(StockTransferRules.CodeErrBusy, StockTransferRules.MsgErrBusy);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            return NotFound();
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return await ConflictAsync(requestId, ex, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockCountSaveResultDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-12-04-15, 17, 18, 35: ≤ 100 dòng, không trùng, dòng thuộc phiếu và còn cần ghi; số đếm / ghi chú kiểm hết TRƯỚC khi đổi. [Side-effect] UPDATE dòng + mốc phiếu + nhật ký từng trường đổi.</remarks>
    public Task<APIResponse<StockCountSaveResultDTO>> SaveDraft(SaveStockCountDraftCommand model, CancellationToken ct = default)
        => RunDraftAsync(model, requireDate: false, async (count, _) =>
        {
            var items = model.Lines ?? [];
            if (items.Count > StockCountRules.MaxDraftLines)
                return Fail(StockCountRules.CodeInvalid, StockCountRules.MsgTooManyLines, nameof(model.Lines), count.Id);
            if (items.Select(x => x.LineId).Distinct().Count() != items.Count)
                return Fail(StockCountRules.CodeInvalid, StockCountRules.MsgLineRepeated, nameof(model.Lines), count.Id);

            var ids = items.Select(x => x.LineId).ToList();
            var lines = ids.Count == 0 ? [] : await _lines.SearchAsync(false, x => ids.Contains(x.Id) && x.StockCountId == count.Id, cancellationToken: ct);
            var byId = lines.ToDictionary(x => x.Id);
            var errors = new List<StockCountLineResultDTO>();
            foreach (var item in items)
            {
                if (!byId.TryGetValue(item.LineId, out var line))
                    errors.Add(new StockCountLineResultDTO { LineId = item.LineId, Message = StockCountRules.MsgLineNotInCount });
                else if (!StockCountRules.NeedsPosting(line.Result))
                    errors.Add(new StockCountLineResultDTO { LineId = line.Id, ProductId = line.ProductId, Result = line.Result, Message = StockCountRules.MsgNotSupported });
                else if (StockCountRules.CheckCount(item.CountedQuantity) is { } countError)
                    errors.Add(new StockCountLineResultDTO { LineId = line.Id, ProductId = line.ProductId, Result = line.Result, Message = countError });
                else if (StockCountRules.Clean(item.Note) is { Length: > StockCountRules.LineNoteMaxLength })
                    errors.Add(new StockCountLineResultDTO { LineId = line.Id, ProductId = line.ProductId, Result = line.Result, Message = StockCountRules.MsgLineNoteTooLong });
            }

            if (errors.Count > 0)
            {
                var rejected = Fail(StockCountRules.CodeCountInvalid, errors[0].Message!, nameof(model.Lines), count.Id);
                rejected.Data.Lines = errors;
                return rejected;
            }

            var names = await ProductNamesAsync(lines.Select(x => x.ProductId), ct);
            var logs = new List<LogLine>();
            foreach (var item in items)
            {
                var line = byId[item.LineId];
                var note = StockCountRules.Clean(item.Note);
                var changed = false;
                if (line.CountedQuantity != item.CountedQuantity)
                {
                    logs.Add(LineLog(count.Id, names, line, $"Số đếm: {Qty(line.CountedQuantity)} → {Qty(item.CountedQuantity)}"));
                    line.CountedQuantity = item.CountedQuantity;
                    changed = true;
                }

                if (!string.Equals(line.Note, note, StringComparison.Ordinal))
                {
                    logs.Add(LineLog(count.Id, names, line, $"Ghi chú dòng: {ChangeLogText.Quote(line.Note, 200)} → {ChangeLogText.Quote(note, 200)}"));
                    line.Note = note;
                    changed = true;
                }

                if (changed)
                    Stamp(line);
            }

            if (logs.Count > 0)
            {
                Stamp(count);
                await _lines.SaveChangesAsync(ct);
                await _logService.AddLogsAsync(logs);
            }

            return APIResponseWith<StockCountSaveResultDTO>.StatusOk(Saved(count));
        }, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] R-12-04-10, 11, 13, 14, 36: KHÔNG khoá Product (chỉ đọc tồn — mốc so sánh, kiểm lại dưới khoá lúc ghi); kết quả KHÔNG mang tồn (đếm mù). [Side-effect] INSERT một dòng + mốc phiếu + nhật ký.</remarks>
    public Task<APIResponse<StockCountSaveResultDTO>> AddLine(AddStockCountLineCommand model, CancellationToken ct = default)
        => RunDraftAsync(model, requireDate: true, async (count, day) =>
        {
            if (model.ProductId is not > 0)
                return Fail(StockCountRules.CodeInvalid, StockTransferRules.MsgProductRequired, nameof(model.ProductId), count.Id);
            var productId = model.ProductId.Value;
            var product = await _products.FirstOrDefaultAsync(x => x.Id == productId, cancellationToken: ct);   // có phạm vi ⇒ sản phẩm khách sạn khác không thấy
            if (product is null)
                return Fail(StockCountRules.CodeNotFound, ResponseMessages.NotFound, nameof(model.ProductId), count.Id);
            if (!product.UseWarehouse)
                return Fail(StockCountRules.CodeInvalid, StockTransferRules.MsgProductNotTracked, nameof(model.ProductId), count.Id);
            if (await _lines.AnyAsync(x => x.StockCountId == count.Id && x.ProductId == productId, ct))
                return Fail(StockCountRules.CodeInvalid, StockCountRules.MsgLineDuplicate, nameof(model.ProductId), count.Id);
            if (await _lines.CountAsync(x => x.StockCountId == count.Id, ct) >= StockCountRules.MaxExpectedLines)
                return Fail(StockCountRules.CodeInvalid, StockCountRules.MsgTooManyCountLines, nameof(model.ProductId), count.Id);

            var stock = (await _movements.GetStockByWarehouseAsync(product.Id, [count.WarehouseId], day!.Value, ct)).GetValueOrDefault(count.WarehouseId);
            await _lines.AddAsync(NewLine(count.Id, product, stock), ct);
            Stamp(count);
            await _lines.SaveChangesAsync(ct);
            await _logService.AddLogAsync(count.Id, $"Thêm dòng phiếu kiểm kê {count.Id}: sản phẩm {ChangeLogText.Quote(product.Name)} ({product.Code})");
            var result = Saved(count);
            result.AddedCount = 1;
            return APIResponseWith<StockCountSaveResultDTO>.StatusOk(result);
        }, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] R-12-04-12: mọi sản phẩm UseWarehouse (mọi Status) chưa có dòng; tồn đọc bằng MỘT câu GROUP BY. [Side-effect] INSERT nhiều dòng (một lần lưu) + nhật ký.</remarks>
    public Task<APIResponse<StockCountSaveResultDTO>> AddAllLines(StockCountStateCommand model, CancellationToken ct = default)
        => RunDraftAsync(model, requireDate: true, async (count, day) =>
        {
            var existing = await _lines.SearchAsync(x => x.StockCountId == count.Id, null, x => x.ProductId, ct);   // chiếu Id (A-131)
            var products = await _products.SearchAsync(x => x.UseWarehouse && !existing.Contains(x.Id), q => q.OrderBy(x => x.Id), cancellationToken: ct);
            var result = Saved(count);
            if (products.Count == 0)
                return APIResponseWith<StockCountSaveResultDTO>.StatusOk(result);
            if (existing.Count + products.Count > StockCountRules.MaxExpectedLines)   // trần dòng của phiếu = trần một lệnh Duyệt / Xác nhận (A-131)
                return Fail(StockCountRules.CodeInvalid, StockCountRules.MsgTooManyCountLines, id: count.Id);

            var stock = await WarehouseStockAsync(count.WarehouseId, day!.Value, ct);
            await _lines.AddRangeAsync(products.Select(p => NewLine(count.Id, p, stock.GetValueOrDefault(p.Id))).ToList(), ct);
            Stamp(count);
            await _lines.SaveChangesAsync(ct);
            await _logService.AddLogAsync(count.Id, $"Thêm mọi sản phẩm theo dõi kho vào phiếu kiểm kê {count.Id}: {products.Count} dòng");
            result = Saved(count);
            result.AddedCount = products.Count;
            return APIResponseWith<StockCountSaveResultDTO>.StatusOk(result);
        }, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] R-12-04-17, 19: chỉ dòng Chưa ghi / Tồn đã đổi; phiếu còn ≥ 1 dòng và mọi dòng xong ⇒ Đã ghi trong cùng giao dịch (nhật ký PostStockCount). [Side-effect] DELETE dòng + mốc phiếu + nhật ký.</remarks>
    public Task<APIResponse<StockCountSaveResultDTO>> RemoveLine(RemoveStockCountLineCommand model, CancellationToken ct = default)
        => RunDraftAsync(model, requireDate: false, async (count, _) =>
        {
            var lineId = model.LineId ?? 0;
            var lines = await _lines.SearchAsync(false, x => x.StockCountId == count.Id, cancellationToken: ct);
            var line = lines.FirstOrDefault(x => x.Id == lineId);
            if (line is null)
                return Fail(StockCountRules.CodeNotFound, StockCountRules.MsgLineNotInCount, nameof(model.LineId), count.Id);
            if (!StockCountRules.NeedsPosting(line.Result))
                return Fail(StockCountRules.CodeNotSupported, StockCountRules.MsgNotSupported, nameof(model.LineId), count.Id);

            var names = await ProductNamesAsync([line.ProductId], ct);
            _lines.Delete(line);
            var remaining = lines.Where(x => x.Id != line.Id).Select(x => x.Result).ToList();
            var posted = StockCountRules.AllDone(remaining);
            if (posted)
                count.Status = EStockCountStatus.Posted;
            Stamp(count);
            await _lines.SaveChangesAsync(ct);
            await _logService.AddLogAsync(count.Id, $"Bỏ dòng phiếu kiểm kê {count.Id}: sản phẩm {ChangeLogText.Quote(names.GetValueOrDefault(line.ProductId))}");
            if (posted)
                await _logService.AddLogAsync(count.Id, $"PostStockCount: phiếu kiểm kê {count.Id} — Trạng thái: {EStockCountStatus.Draft.ToDisplayName()} → {EStockCountStatus.Posted.ToDisplayName()} (mọi dòng còn lại đã xong sau khi bỏ dòng)");
            return APIResponseWith<StockCountSaveResultDTO>.StatusOk(Saved(count));
        }, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] R-12-04-13, 14: ExpectedStock + UnitPrice của MỌI dòng cần ghi tính lại tại ngày hệ thống (MỘT câu GROUP BY); KHÔNG đổi CountDate / số đếm / Kết quả; kết quả không mang tồn (đếm mù). [Side-effect] UPDATE dòng + mốc + nhật ký.</remarks>
    public Task<APIResponse<StockCountSaveResultDTO>> RefreshStock(StockCountStateCommand model, CancellationToken ct = default)
        => RunDraftAsync(model, requireDate: true, async (count, day) =>
        {
            var lines = (await _lines.SearchAsync(false, x => x.StockCountId == count.Id, cancellationToken: ct)).Where(x => StockCountRules.NeedsPosting(x.Result)).ToList();
            if (lines.Count > 0)
            {
                var stock = await WarehouseStockAsync(count.WarehouseId, day!.Value, ct);
                var productIds = lines.Select(x => x.ProductId).Distinct().ToList();
                var prices = (await _products.GetAllAsync(x => productIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Price);
                foreach (var line in lines)
                {
                    line.ExpectedStock = stock.GetValueOrDefault(line.ProductId);
                    if (prices.TryGetValue(line.ProductId, out var price))
                        line.UnitPrice = price;
                    Stamp(line);
                }

                Stamp(count);
                await _lines.SaveChangesAsync(ct);
            }

            await _logService.AddLogAsync(count.Id, $"Lấy lại tồn phiếu kiểm kê {count.Id}: {lines.Count} dòng cần ghi, ngày {StockTransferRules.FormatDate(day!.Value)}");
            return APIResponseWith<StockCountSaveResultDTO>.StatusOk(Saved(count));
        }, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] K62 (R-12-04-39): phiếu Nháp không có dòng Đã ghi / Khớp / Bỏ qua ⇒ xoá THẬT phiếu + mọi dòng (DEV CHỐT 5 — không thêm giá trị enum). [Side-effect] DELETE + nhật ký DeleteStockCount.</remarks>
    public Task<APIResponse<StockCountSaveResultDTO>> Delete(StockCountStateCommand model, CancellationToken ct = default)
        => RunDraftAsync(model, requireDate: false, async (count, _) =>
        {
            var lines = await _lines.SearchAsync(false, x => x.StockCountId == count.Id, cancellationToken: ct);
            if (lines.Any(x => StockCountRules.IsDone(x.Result)))
                return Fail(StockCountRules.CodeDeleteNotAllowed, StockCountRules.MsgDeleteNotAllowed, id: count.Id);

            foreach (var line in lines)
                _lines.Delete(line);
            _counts.Delete(count);
            await _counts.SaveChangesAsync(ct);
            await _logService.AddLogAsync(count.Id, $"DeleteStockCount: xoá phiếu kiểm kê nháp {count.Id} cùng {lines.Count} dòng; lý do kiểm kê {ChangeLogText.Quote(count.Reason, 200)}");
            return APIResponseWith<StockCountSaveResultDTO>.StatusOk(new StockCountSaveResultDTO { Id = count.Id });
        }, ct);

    /// <summary>
    /// Hàm làm gì: khuôn chung một giao dịch của thao tác trên phiếu Nháp (R-12-04-35, 36, 38): hình dạng + tra <c>RequestId</c> → giao dịch { S TimeSystem (<paramref name="requireDate"/> ⇒ NO_SYSTEM_DATE) → X StockCount → so mốc → Nháp → <paramref name="body"/> → CommandRequest OK }.
    /// Lệch mốc ⇒ ERR-STATE lưu ở giao dịch riêng. Tham số: lệnh, có cần ngày hệ thống, thân riêng, token. Trả về: phản hồi. Tác dụng phụ: như thân + CommandRequest.
    /// </summary>
    private async Task<APIResponse<StockCountSaveResultDTO>> RunDraftAsync(StockCountStateCommand model, bool requireDate, DraftBody body, CancellationToken ct)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<StockCountSaveResultDTO>(requestId);
            if (shape is not null)
                return shape;
            var replay = await _guard.ReplayAsync<StockCountSaveResultDTO>(requestId, StockCountRules.MsgStateFallback, result => RebuildAsync(result, ct), ct);
            if (replay is not null)
                return replay;
            if (model.Id is not > 0)
                return NotFound();
            if (model.ExpectedStatus is not { } expectedStatus)
                return Fail(StockTransferRules.CodeErrInput, StockTransferRules.MsgErrInput, nameof(model.ExpectedStatus));

            var id = model.Id.Value;
            var timeout = await LockTimeoutAsync(ct);
            var outcome = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var day = (await _rowLock.LockSystemDateAsync(timeout, ct))?.Date;
                if (requireDate && day is null)
                    return new DraftOutcome(Fail(StockTransferRules.CodeNoSystemDate, StockTransferRules.MsgNoSystemDate, id: id), null);
                if (!await _countLock.LockStockCountAsync(id, timeout, ct))
                    return new DraftOutcome(NotFound(id), null);
                var count = await LoadTrackedCountAsync(id, ct);
                if (count is null)
                    return new DraftOutcome(NotFound(id), null);
                if (!Matches(count, expectedStatus, model.ExpectedUpdatedDate))
                    return new DraftOutcome(null, count);
                if (count.Status != EStockCountStatus.Draft)
                    return new DraftOutcome(Fail(StockCountRules.CodeNotSupported, StockCountRules.MsgNotSupported, id: id), null);

                var response = await body(count, day);
                if (response.Status && response.Data is { } data)
                    await _guard.StoreOkAsync(requestId, Slim(data), ct);
                return new DraftOutcome(response, null);
            }, IsolationLevel.ReadCommitted, ct);

            return outcome.Conflict is { } conflict
                ? await StateChangedAsync(requestId, conflict.Id, conflict.Status, ct)
                : outcome.Response!;
        }
        catch (StockTransferLockTimeoutException ex)
        {
            _logger.LogWarning(ex, "Phiếu kiểm kê: chờ khoá quá hạn");
            return Fail(StockTransferRules.CodeErrBusy, StockTransferRules.MsgErrBusy);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            return NotFound();
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return await ConflictAsync(requestId, ex, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockCountSaveResultDTO>(ex); }
    }

    /// <summary>Lần ghi vỡ khoá duy nhất: lần gửi song song cùng <c>RequestId</c> đã thắng ⇒ phát lại kết quả của nó; không có ⇒ ERR-STATE dự phòng (dòng trùng sản phẩm do lệnh song song).</summary>
    private async Task<APIResponse<StockCountSaveResultDTO>> ConflictAsync(string requestId, DbUpdateException error, CancellationToken ct)
    {
        try
        {
            var replay = await _guard.ReplayAsync<StockCountSaveResultDTO>(requestId, StockCountRules.MsgStateFallback, result => RebuildAsync(result, ct), ct);
            if (replay is not null)
                return replay;
            _logger.LogWarning(error, "Phiếu kiểm kê: vỡ khoá duy nhất khi ghi");
            return CommandRequestGuard.ErrState<StockCountSaveResultDTO>(StockCountRules.MsgStateFallback);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockCountSaveResultDTO>(ex); }
    }

    /// <summary>Dòng mới: ExpectedStock = tồn tại ngày hệ thống (R-12-04-13), UnitPrice = giá bán chép (R-12-04-14), Kết quả Chưa ghi.</summary>
    private StockCountLine NewLine(int countId, Product product, decimal stock) => new()
    {
        StockCountId = countId, ProductId = product.Id, ExpectedStock = stock, UnitPrice = product.Price, Result = EStockCountLineResult.NotPosted,
        CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId,
    };

    /// <summary>Tên sản phẩm theo Id (một truy vấn).</summary>
    private async Task<Dictionary<int, string>> ProductNamesAsync(IEnumerable<int> productIds, CancellationToken ct)
    {
        var ids = productIds.Distinct().ToList();
        return ids.Count == 0 ? [] : (await _products.GetAllAsync(x => ids.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
    }

    /// <summary>Một dòng nhật ký «trường: cũ → mới» của một dòng phiếu (A-67).</summary>
    private static LogLine LineLog(int countId, Dictionary<int, string> names, StockCountLine line, string change)
        => new(StockCountRules.LogObject, countId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            $"Phiếu kiểm kê {countId}, sản phẩm {ChangeLogText.Quote(names.GetValueOrDefault(line.ProductId))}: {change}");

    /// <summary>Số lượng trong nhật ký («—» khi trống).</summary>
    private static string Qty(decimal? value) => value is { } v ? StockTransferRules.FormatQuantity(v) : ChangeLogText.Empty;
}
