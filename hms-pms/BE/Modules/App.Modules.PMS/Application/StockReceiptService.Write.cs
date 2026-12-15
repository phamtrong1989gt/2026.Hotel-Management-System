using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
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
/// Phần GHI của <see cref="StockReceiptService"/> — K57 <c>ReceiveStock</c> (lập phiếu) và K81 <c>CancelStockReceipt</c> (huỷ phiếu). Mỗi lệnh là MỘT giao dịch TX-13 mức <c>ReadCommitted</c> (R-12-03-13):
/// hình dạng <c>RequestId</c> → tra <c>RequestId</c> → (lập) <c>ExpectedDate</c> → { khoá chia sẻ <c>TimeSystem</c> + đọc lại ngày → khoá độc quyền <c>Product</c> theo <c>Id</c> TĂNG → kiểm → ghi phiếu + dòng sổ →
/// tồn sau ghi (EV-13 cho sản phẩm còn âm) → MỘT dòng nhật ký → <c>CommandRequest</c> OK }. CHỈ kết quả <c>OK</c> được lưu theo <c>RequestId</c> (R-12-03-15); mọi từ chối khác không ghi gì (R-12-03-24).
/// </summary>
public partial class StockReceiptService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Chờ khoá quá <c>(GateRunTimeoutSeconds ?? 60) + 5</c> giây ⇒ <c>ERR-BUSY</c> (R-12-03-14); sản phẩm / kho của khách sạn khác ⇒ <c>HOTEL_MISMATCH</c> hoặc câu theo ô (R-12-03-2); mọi từ chối không ghi gì.
    /// Hai lần gửi song song cùng <c>RequestId</c>: bên thua nhận kết quả đã lưu của bên thắng (chỉ mục duy nhất của <c>CommandRequest</c>). Tồn âm KHÔNG chặn: phát EV-13 mỗi sản phẩm còn âm (R-12-03-16).
    /// </remarks>
    public async Task<APIResponse<StockReceiptSaveResultDTO>> Create(CreateStockReceiptCommand model, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<StockReceiptSaveResultDTO>(requestId);
            if (shape is not null)
                return shape;

            var replay = await _guard.ReplayAsync<StockReceiptSaveResultDTO>(requestId, StockRules.MsgStateFallback, result => RebuildAsync(result, ct), ct);
            if (replay is not null)
                return replay;

            // [Guard] Thiếu / sai ngày hệ thống hộp đã đọc ⇒ ERR-INPUT, TRƯỚC khi lấy khoá (R-12-03-12).
            if (!StockTransferRules.TryParseBusinessDate(model.ExpectedDate, out var expectedDate))
                return Reject(StockTransferRules.CodeErrInput, StockTransferRules.MsgErrInput);

            var lockTimeout = await LockTimeoutAsync(ct);
            return await _transaction.ExecuteInTransactionAsync(
                () => RunCreateAsync(requestId, model, expectedDate, lockTimeout, ct),
                IsolationLevel.ReadCommitted, ct);
        }
        catch (StockTransferLockTimeoutException ex)
        {
            _logger.LogWarning(ex, "Lập phiếu nhập kho: chờ khoá TX-13 quá hạn");
            return Reject(StockTransferRules.CodeErrBusy, StockTransferRules.MsgErrBusy);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            // R-12-03-2: sản phẩm của khách sạn khác (gọi thẳng API) ⇒ từ chối, không ghi, không tiết lộ.
            return Reject(StockRules.CodeHotelMismatch, ResponseMessages.NotFound);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return await ConflictAsync(requestId, ex, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockReceiptSaveResultDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Lý do bắt buộc (sau khi bỏ khoảng trắng) tối đa 500 ký tự; phiếu đọc lại SAU khi có khoá, không còn <c>Đã nhập</c> ⇒ <c>ERR-STATE</c> (không lưu); mỗi dòng của phiếu sinh MỘT dòng <c>Export</c> mang ngày hệ thống lúc huỷ;
    /// tồn âm do huỷ KHÔNG chặn, chỉ phát EV-13 và báo trong kết quả (R-12-03-16, R-12-03-26). Phiếu của khách sạn khác coi như không tìm thấy.
    /// </remarks>
    public async Task<APIResponse<StockReceiptSaveResultDTO>> Cancel(CancelStockReceiptCommand model, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<StockReceiptSaveResultDTO>(requestId);
            if (shape is not null)
                return shape;

            var replay = await _guard.ReplayAsync<StockReceiptSaveResultDTO>(requestId, StockRules.MsgStateFallback, result => RebuildAsync(result, ct), ct);
            if (replay is not null)
                return replay;

            var reason = StockReceiptRules.Clean(model.Reason);
            if (reason is null)
                return RejectAt(nameof(model.Reason), StockReceiptRules.MsgReasonRequired);
            if (reason.Length > StockReceiptRules.ReasonMaxLength)
                return RejectAt(nameof(model.Reason), StockReceiptRules.MsgReasonTooLong);
            if (model.Id is not > 0)
                return RejectAt(nameof(model.Id), StockReceiptRules.MsgNotFound);

            var lockTimeout = await LockTimeoutAsync(ct);
            return await _transaction.ExecuteInTransactionAsync(
                () => RunCancelAsync(requestId, model.Id.Value, reason, lockTimeout, ct),
                IsolationLevel.ReadCommitted, ct);
        }
        catch (StockTransferLockTimeoutException ex)
        {
            _logger.LogWarning(ex, "Huỷ phiếu nhập kho: chờ khoá TX-13 quá hạn");
            return Reject(StockTransferRules.CodeErrBusy, StockTransferRules.MsgErrBusy);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            return Reject(StockRules.CodeHotelMismatch, ResponseMessages.NotFound);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return await ConflictAsync(requestId, ex, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockReceiptSaveResultDTO>(ex); }
    }

    /// <summary>Thân giao dịch lập phiếu: mọi từ chối trả về TRƯỚC khi ghi bất cứ dòng nào (giao dịch rỗng); lỗi ghi ném ra để hoàn cả giao dịch.</summary>
    private async Task<APIResponse<StockReceiptSaveResultDTO>> RunCreateAsync(
        string requestId, CreateStockReceiptCommand model, DateTime expectedDate, TimeSpan lockTimeout, CancellationToken ct)
    {
        // Khoá 1 (R-12-03-13): chia sẻ hàng TimeSystem TRƯỚC TIÊN, đọc lại ngày hệ thống dưới khoá.
        var lockedDate = await _rowLock.LockSystemDateAsync(lockTimeout, ct);
        if (lockedDate is not { } current)
            return Reject(StockTransferRules.CodeNoSystemDate, StockTransferRules.MsgNoSystemDate);
        var day = current.Date;
        if (day != expectedDate)
        {
            var changed = Reject(StockTransferRules.CodeErrDay, StockTransferRules.DayChangedMessage(expectedDate, day));
            changed.Data.SystemDate = day;
            return changed;
        }

        // Hình dạng phiếu (chưa cần khoá sản phẩm): số dòng, mỗi dòng có sản phẩm, có kho.
        var lines = model.Lines ?? [];
        if (lines.Count == 0)
            return RejectAt(StockReceiptRules.FieldLines, StockReceiptRules.MsgNoLines);
        if (lines.Count > StockReceiptRules.MaxLines)
            return RejectAt(StockReceiptRules.FieldLines, StockReceiptRules.MsgTooManyLines);
        for (var i = 0; i < lines.Count; i++)
        {
            if (lines[i] is null || lines[i].ProductId is not > 0)
                return RejectAt(StockReceiptRules.FieldLines, StockReceiptRules.MissingProductMessage(i + 1));
        }

        if (model.WarehouseId is not > 0)
            return RejectAt(nameof(model.WarehouseId), StockRules.MsgWarehouseRequired);

        // Khoá 2 (R-12-03-13): độc quyền hàng Product của MỌI sản phẩm trong phiếu theo Id TĂNG DẦN — hai phiếu chồng sản phẩm không khoá chéo nhau; tồn của lệnh sau thấy lệnh trước.
        var productIds = lines.Select(x => x.ProductId!.Value).Distinct().Order().ToList();
        foreach (var productId in productIds)
            await _rowLock.LockProductAsync(productId, lockTimeout, ct);

        // Kho: truy vấn THEO ĐIỀU KIỆN trên repository có phạm vi ⇒ kho khách sạn khác không thấy ⇒ cùng câu với kho đã ngừng (R-12-03-4).
        var warehouseId = model.WarehouseId.Value;
        var warehouse = await _warehouses.FirstOrDefaultAsync(x => x.Id == warehouseId, cancellationToken: ct);
        if (warehouse is not { IsActive: true })
            return RejectAt(nameof(model.WarehouseId), StockRules.MsgWarehouseInvalid);

        var products = (await _products.GetAllAsync(x => productIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        foreach (var productId in productIds.Where(x => !products.ContainsKey(x)))
        {
            // Id không có trong phạm vi khách sạn: khách sạn khác ⇒ GetByIdAsync ném HotelAccessDeniedException (HOTEL_MISMATCH); không tồn tại ⇒ báo ở ô Lines.
            var other = await _products.GetByIdAsync(productId, cancellationToken: ct);
            if (other == null)
                return RejectAt(StockReceiptRules.FieldLines, StockReceiptRules.MsgProductMissing);
            products[productId] = other;
        }

        // Từng dòng theo thứ tự gửi: cờ theo dõi kho → còn sử dụng → trùng sản phẩm → số lượng (R-12-03-3, -5, -20); lỗi nêu tên sản phẩm của dòng sai.
        var seen = new HashSet<int>();
        foreach (var line in lines)
        {
            var product = products[line.ProductId!.Value];
            if (!product.UseWarehouse)
                return RejectAt(StockReceiptRules.FieldLines, StockReceiptRules.LineMessage(product.Name, StockTransferRules.MsgProductNotTracked));
            if (!product.Status)
                return RejectAt(StockReceiptRules.FieldLines, StockReceiptRules.LineMessage(product.Name, StockTransferRules.MsgProductInactive));
            if (!seen.Add(product.Id))
                return RejectAt(StockReceiptRules.FieldLines, StockReceiptRules.DuplicateMessage(product.Name));
            var quantityError = StockRules.CheckQuantity(line.Quantity);
            if (quantityError is not null)
                return RejectAt(StockReceiptRules.FieldLines, StockReceiptRules.LineMessage(product.Name, quantityError));
        }

        var supplier = StockReceiptRules.Clean(model.SupplierName);
        if (supplier is { Length: > StockReceiptRules.SupplierMaxLength })
            return RejectAt(nameof(model.SupplierName), StockReceiptRules.MsgSupplierTooLong);
        var note = StockReceiptRules.Clean(model.Note);
        if (note is { Length: > StockReceiptRules.NoteMaxLength })
            return RejectAt(nameof(model.Note), StockTransferRules.MsgNoteTooLong);

        var receipt = new StockReceipt
        {
            WarehouseId = warehouse.Id,
            Date = day,
            SupplierName = supplier,
            Note = note,
            Status = EStockReceiptStatus.Posted,
            CreatedDate = AppClock.Now,
            CreatedUser = _currentUser.UserId,
        };
        // Id chỉ có SAU lần lưu đầu → phiếu + các dòng sổ + nhật ký + CommandRequest = nhiều commit trong MỘT giao dịch. HotelId do repository có phạm vi đóng dấu (A-83).
        await _repository.AddAsync(receipt, ct);
        await _repository.SaveChangesAsync(ct);

        var movements = new List<StockMovement>();
        foreach (var line in lines)
        {
            var movement = new StockMovement
            {
                ProductId = line.ProductId!.Value,
                WarehouseId = warehouse.Id,
                Type = EStockMovementType.Import,
                Quantity = line.Quantity!.Value,
                Date = day,
                ReferenceTransactionItemId = null,
                StockReceiptId = receipt.Id,
                Note = null,
                CreatedDate = receipt.CreatedDate,
                CreatedUser = receipt.CreatedUser,
            };
            await _movements.AddAsync(movement, ct);
            movements.Add(movement);
        }

        await _movements.SaveChangesAsync(ct);

        var negatives = await PublishNegativesAsync(receipt, movements, products, day, ct);
        await _logService.AddLogAsync(
            receipt.Id,
            StockReceiptRules.ReceiveLogText(receipt.Id, warehouse.Name, day, supplier, movements.Select(x => (products[x.ProductId].Name, x.Quantity)).ToList()));

        var dto = ToDto(receipt);
        await _guard.StoreOkAsync(requestId, SerializeForStore(receipt, day, negatives), ct);
        await HydrateAsync([dto], ct);
        return APIResponseWith<StockReceiptSaveResultDTO>.StatusOk(new StockReceiptSaveResultDTO
        {
            Receipt = dto, ResultCode = CommandRequestGuard.CodeOk, SystemDate = day, NegativeProducts = negatives,
        });
    }

    /// <summary>Thân giao dịch huỷ phiếu: khoá như lập phiếu, ĐỌC LẠI trạng thái phiếu sau khi có khoá (R-12-03-13), rồi ghi dòng Export đối ứng + đổi trạng thái.</summary>
    private async Task<APIResponse<StockReceiptSaveResultDTO>> RunCancelAsync(string requestId, int receiptId, string reason, TimeSpan lockTimeout, CancellationToken ct)
    {
        var lockedDate = await _rowLock.LockSystemDateAsync(lockTimeout, ct);
        if (lockedDate is not { } current)
            return Reject(StockTransferRules.CodeNoSystemDate, StockTransferRules.MsgNoSystemDate);
        var day = current.Date;

        // Tập sản phẩm của phiếu (dòng Import chỉ thêm, không sửa / xoá nên tập này bất biến) — cần TRƯỚC khi khoá sản phẩm; trạng thái phiếu thì đọc lại SAU khoá.
        var imports = (await _movements.GetAllAsync(x => x.StockReceiptId == receiptId && x.Type == EStockMovementType.Import, ct)).OrderBy(x => x.Id).ToList();
        if (imports.Count == 0)
            return RejectAt(nameof(CancelStockReceiptCommand.Id), StockReceiptRules.MsgNotFound);

        var productIds = imports.Select(x => x.ProductId).Distinct().Order().ToList();
        foreach (var productId in productIds)
            await _rowLock.LockProductAsync(productId, lockTimeout, ct);

        var receipt = await _repository.FirstOrDefaultAsync(x => x.Id == receiptId, asNoTracking: false, cancellationToken: ct);
        if (receipt == null)
            return RejectAt(nameof(CancelStockReceiptCommand.Id), StockReceiptRules.MsgNotFound);
        if (receipt.Status != EStockReceiptStatus.Posted)
            return CommandRequestGuard.ErrState<StockReceiptSaveResultDTO>(StockReceiptRules.MsgAlreadyCancelled);

        var products = (await _products.GetAllAsync(x => productIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var warehouse = await _warehouses.FirstOrDefaultAsync(x => x.Id == receipt.WarehouseId, cancellationToken: ct);
        var now = AppClock.Now;
        var userId = _currentUser.UserId;

        var movements = new List<StockMovement>();
        foreach (var line in imports)
        {
            var movement = new StockMovement
            {
                ProductId = line.ProductId,
                WarehouseId = receipt.WarehouseId,
                Type = EStockMovementType.Export,
                Quantity = line.Quantity,
                Date = day,
                ReferenceTransactionItemId = null,
                StockReceiptId = receipt.Id,
                Note = StockReceiptRules.CancelMovementNote(receipt.Id),
                CreatedDate = now,
                CreatedUser = userId,
            };
            await _movements.AddAsync(movement, ct);
            movements.Add(movement);
        }

        await _movements.SaveChangesAsync(ct);

        receipt.Status = EStockReceiptStatus.Cancelled;
        receipt.CancelledDate = now;
        receipt.CancelledUser = userId;
        receipt.CancelReason = reason;
        await _repository.SaveChangesAsync(ct);

        var negatives = await PublishNegativesAsync(receipt, movements, products, day, ct);
        await _logService.AddLogAsync(
            receipt.Id,
            StockReceiptRules.CancelLogText(
                receipt.Id, warehouse?.Name ?? string.Empty, receipt.Date,
                imports.Select(x => (products.TryGetValue(x.ProductId, out var p) ? p.Name : string.Empty, x.Quantity)).ToList(), reason));

        var dto = ToDto(receipt);
        await _guard.StoreOkAsync(requestId, SerializeForStore(receipt, day, negatives), ct);
        await HydrateAsync([dto], ct);
        return APIResponseWith<StockReceiptSaveResultDTO>.StatusOk(new StockReceiptSaveResultDTO
        {
            Receipt = dto, ResultCode = CommandRequestGuard.CodeOk, SystemDate = day, NegativeProducts = negatives,
        });
    }

    /// <summary>
    /// Hàm làm gì: sau khi đã ghi các dòng sổ, tính tồn của (kho, sản phẩm) bằng MỘT câu GROUP BY; mỗi sản phẩm còn âm phát MỘT EV-13 (R-12-03-16, -17) và được trả về để hộp báo. Tồn âm KHÔNG chặn.
    /// Tham số: phiếu; các dòng vừa ghi; sản phẩm theo Id; ngày hệ thống; token huỷ. Trả về: các sản phẩm còn âm (thứ tự dòng). Tác dụng phụ: phát sự kiện vào hàng đợi cùng giao dịch.
    /// </summary>
    private async Task<List<StockReceiptNegativeProductDTO>> PublishNegativesAsync(
        StockReceipt receipt, List<StockMovement> movements, Dictionary<int, Product> products, DateTime day, CancellationToken ct)
    {
        var stocks = await _movements.GetStockByProductsAsync(movements.Select(x => x.ProductId).Distinct().ToList(), receipt.WarehouseId, day, ct);
        var negatives = new List<StockReceiptNegativeProductDTO>();
        foreach (var movement in movements)
        {
            var after = stocks.GetValueOrDefault(movement.ProductId);
            if (after >= 0)
                continue;

            await _events.PublishAsync(new StockNegativeEvent(receipt.HotelId, movement.ProductId, receipt.WarehouseId, after, day, movement.Id), ct);
            negatives.Add(new StockReceiptNegativeProductDTO
            {
                ProductId = movement.ProductId,
                ProductName = products.TryGetValue(movement.ProductId, out var product) ? product.Name : string.Empty,
                StockAfter = after,
            });
        }

        return negatives;
    }

    /// <summary>Thời hạn chờ khoá (R-12-03-14): CF-31 <c>Hotel.GateRunTimeoutSeconds</c> (trống = 60) cộng 5 giây — MOD-12 không đặt thời hạn riêng.</summary>
    private async Task<TimeSpan> LockTimeoutAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
        return TimeSpan.FromSeconds((hotel?.GateRunTimeoutSeconds ?? HotelDefaults.GateRunTimeoutSeconds) + StockTransferRules.LockGraceSeconds);
    }

    /// <summary>Lần ghi bị vỡ khoá duy nhất (lần gửi song song cùng <c>RequestId</c> đã thắng) ⇒ phát lại kết quả đã lưu; không có thì lỗi chung.</summary>
    private async Task<APIResponse<StockReceiptSaveResultDTO>> ConflictAsync(string requestId, DbUpdateException error, CancellationToken ct)
    {
        try
        {
            return await _guard.ReplayAsync<StockReceiptSaveResultDTO>(requestId, StockRules.MsgStateFallback, result => RebuildAsync(result, ct), ct)
                ?? _logger.LogErrorAndReturn<StockReceiptSaveResultDTO>(error);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockReceiptSaveResultDTO>(ex); }
    }

    /// <summary>Dựng lại phần KHÔNG lưu của kết quả cũ (tên kho, số dòng, tên sản phẩm, người lập / huỷ).</summary>
    private async Task RebuildAsync(StockReceiptSaveResultDTO result, CancellationToken ct)
    {
        if (result.Receipt is { } receipt)
            await HydrateAsync([receipt], ct);
    }

    /// <summary>JSON lưu ở <c>CommandRequest.ResultJson</c>: CHỈ Id + trường nghiệp vụ của phiếu, ngày hệ thống và các sản phẩm còn âm (tên kho, người, số dòng dựng lại khi phát lại).</summary>
    private static string SerializeForStore(StockReceipt receipt, DateTime day, List<StockReceiptNegativeProductDTO> negatives)
        => CommandRequestGuard.Serialize(new StockReceiptSaveResultDTO
        {
            Receipt = ToDto(receipt), ResultCode = CommandRequestGuard.CodeOk, SystemDate = day, NegativeProducts = negatives,
        });

    /// <summary>Phong bì từ chối mang mã kết quả.</summary>
    private static APIResponse<StockReceiptSaveResultDTO> Reject(string code, string message)
    {
        var response = APIResponseWith<StockReceiptSaveResultDTO>.WithMessage(false, message);
        response.Data = new StockReceiptSaveResultDTO { ResultCode = code };
        return response;
    }

    /// <summary>Từ chối với lỗi gắn vào một ô, không ghi gì.</summary>
    private static APIResponse<StockReceiptSaveResultDTO> RejectAt(string field, string message)
        => APIResponseWith<StockReceiptSaveResultDTO>.WithMessage(false, message, field);
}
