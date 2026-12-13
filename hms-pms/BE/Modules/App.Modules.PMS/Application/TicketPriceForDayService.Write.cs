using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

public partial class TicketPriceForDayService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Thứ tự: ngữ cảnh (R-04-01-14/15) → có ô (R-04-01-23) → từng ô trong ngữ cảnh, không lặp (R-04-01-19), giá mới và giá lúc Tìm kiếm hợp lệ (R-04-01-8) → MỘT giao dịch (R-04-01-24).
    /// [Rule] Trong giao dịch: khoá ngoại cùng khách sạn (R-04-01-2) → một loại phòng được gửi (kể cả loại không có ô nào) đã Ngừng sử dụng ⇒ từ chối cả lệnh (R-04-01-51) → so TẤT CẢ ô với giá lúc Tìm kiếm trước khi sửa ô nào; cột Giá là concurrency token nên câu UPDATE còn kèm điều kiện giá cũ, ô tạo mới dựa vào chỉ mục duy nhất — lệch / trùng khoá ⇒ huỷ cả lệnh (R-04-01-25).
    /// Mức cô lập ReadCommitted: người ghi chen giữa bị bắt bằng điều kiện giá cũ / chỉ mục duy nhất và nhận đúng câu «giá đã đổi» thay vì khoá chết.
    /// [Side-effect] Ghi giá, nhật ký từng trường (R-04-01-46), MỘT dòng nhật ký thao tác tổng (R-04-01-47), một EV-22 (R-04-01-45). Cảnh báo giá bất thường không chặn ở máy chủ (R-04-01-10).
    /// </remarks>
    public async Task<APIResponse<DayPriceWriteResultDTO>> ApplyAsync(ApplyDayPriceCommand command, CancellationToken ct = default)
    {
        try
        {
            var (context, error) = ReadContext(command);
            if (context is null)
                return Reject<DayPriceWriteResultDTO>(error!.Value.Message, error.Value.Field);
            // [Guard] Lệnh không có ô nào ⇒ từ chối, không ghi, không phát sự kiện (R-04-01-23).
            if (command.Cells is not { Count: > 0 })
                return Reject<DayPriceWriteResultDTO>(DayPriceMessages.NoChange);

            var cellError = CheckCells(command.Cells, context);
            if (cellError != null)
                return Reject<DayPriceWriteResultDTO>(cellError.Value.Message, cellError.Value.Field);

            var cellRoomTypes = command.Cells.Select(x => x.RoomTypeId).Distinct().ToList();
            var minDate = command.Cells.Min(x => x.Date!.Value.Date);
            var maxDate = command.Cells.Max(x => x.Date!.Value.Date);

            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var group = await RequirePartnerGroupAsync(context.PartnerGroupId, ct);
                var roomTypes = await RequireRoomTypesAsync(context.RoomTypeIds, ct);
                // [Guard] Một loại phòng được gửi đã Ngừng sử dụng ⇒ từ chối cả lệnh, không ghi (R-04-01-51).
                var stopped = StoppedRoomTypeMessage(roomTypes, DayPriceMessages.RoomTypeStoppedGridFormat);
                if (stopped != null)
                    return Reject<DayPriceWriteResultDTO>(stopped, nameof(ApplyDayPriceCommand.RoomTypeIds));

                var current = await LoadCellsAsync(context.PartnerGroupId, cellRoomTypes, minDate, maxDate, tracked: true, ct);

                // [Guard] Một ô lệch (đã sửa, đã xoá hoặc đã có người tạo từ lúc Tìm kiếm) ⇒ huỷ cả lệnh, chưa sửa ô nào (R-04-01-25).
                if (command.Cells.Any(x => IsStale(x, current)))
                    return Reject<DayPriceWriteResultDTO>(DayPriceMessages.PriceChanged);

                var changes = new List<DayPriceChange>(command.Cells.Count);
                var added = new List<TicketPriceForDay>();
                foreach (var item in command.Cells)
                {
                    var date = item.Date!.Value.Date;
                    var price = item.NewPrice!.Value;
                    if (current.TryGetValue((item.RoomTypeId, date), out var cell))
                    {
                        // [Rule] Ô đã đúng giá và đã NET ⇒ không ghi (R-04-01-26, 45).
                        if (cell.Price == price && cell.IsNET == true) continue;
                        changes.Add(Overwrite(cell, price));
                    }
                    else
                    {
                        var created = NewCell(context.PartnerGroupId, item.RoomTypeId, date, price);
                        added.Add(created);
                        changes.Add(new DayPriceChange(created, null, null, price, true));
                    }
                }

                // [Guard] Không ô nào thật sự đổi ⇒ như lệnh rỗng: không ghi, không phát EV-22 (R-04-01-23, 45).
                if (changes.Count == 0)
                    return Reject<DayPriceWriteResultDTO>(DayPriceMessages.NoChange);

                if (added.Count > 0)
                    await _repository.AddRangeAsync(added, ct);
                await _repository.SaveChangesAsync(ct);
                await WriteChangeLogsAsync(changes, roomTypes, group.Name, ct);
                var changedFrom = changes.Min(x => x.Cell.Date);
                var changedTo = changes.Max(x => x.Cell.Date);
                await _logService.AddLogAsync(0, DayPriceChangeLog.ApplySummary(added.Count, changes.Count - added.Count, group.Name, changedFrom, changedTo));
                await PublishPriceChangedAsync(changes.Select(x => x.Cell.RoomTypeId), context.PartnerGroupId, changedFrom, changedTo, ct);

                return APIResponseWith<DayPriceWriteResultDTO>.StatusOk(new DayPriceWriteResultDTO
                {
                    CreatedCount = added.Count,
                    UpdatedCount = changes.Count - added.Count,
                    SkippedCount = command.Cells.Count - changes.Count,
                });
            }, IsolationLevel.ReadCommitted, ct);
        }
        catch (HotelReferenceNotFoundException)
        {
            return Reject<DayPriceWriteResultDTO>(DayPriceMessages.ReferenceInvalid);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Người khác sửa / xoá ô giữa lúc nạp và lúc lưu: câu UPDATE kèm giá cũ chạm 0 dòng (R-04-01-25).
            return Reject<DayPriceWriteResultDTO>(DayPriceMessages.PriceChanged);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // Người khác tạo trước ô này: không để lộ lỗi trùng khoá (R-04-01-25).
            return Reject<DayPriceWriteResultDTO>(DayPriceMessages.PriceChanged);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (áp giá ngày tranh khoá với lượt ghi giá ngày khác): SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ báo «thử lại», không phải lỗi hệ thống (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03).
            _logger.LogInformation("Deadlock khi áp giá ngày — giao dịch đã huỷ, báo người dùng thử lại.");
            return Reject<DayPriceWriteResultDTO>(ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<DayPriceWriteResultDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Một loại phòng được gửi đã Ngừng sử dụng ⇒ từ chối cả lệnh, không xoá ô nào (R-04-01-51). Ô bị xoá = ô đang có giá trong ngữ cảnh có thứ khớp thứ đã tick, chọn TRONG giao dịch (R-04-01-27); khoá ngoại kiểm trong cùng giao dịch (R-04-01-2); đếm tham chiếu DC-12 theo lô ≤ 100 mã trong cùng giao dịch, một ô còn tham chiếu thì không xoá ô nào (R-04-01-28).
    /// [Side-effect] Xoá thật, nhật ký giá cũ từng ô, MỘT dòng nhật ký thao tác tổng (R-04-01-47), một EV-22. Giá đã chốt của đơn đặt không bị đụng (R-04-01-13).
    /// </remarks>
    public async Task<APIResponse<DayPriceWriteResultDTO>> DeletePricesAsync(DeleteDayPriceCommand command, CancellationToken ct = default)
    {
        try
        {
            var (context, error) = ReadContext(command);
            if (context is null)
                return Reject<DayPriceWriteResultDTO>(error!.Value.Message, error.Value.Field);
            // [Guard] Chưa tick thứ nào, hoặc giá trị ngoài 0..6 (R-04-01-27).
            if (command.Weekdays is not { Count: > 0 } || command.Weekdays.Any(x => x is < 0 or > 6))
                return Reject<DayPriceWriteResultDTO>(DayPriceMessages.NoWeekday, nameof(DeleteDayPriceCommand.Weekdays));

            var weekdays = command.Weekdays.Select(x => (DayOfWeek)x).ToHashSet();

            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var group = await RequirePartnerGroupAsync(context.PartnerGroupId, ct);
                var roomTypes = await RequireRoomTypesAsync(context.RoomTypeIds, ct);
                // [Guard] Một loại phòng được gửi đã Ngừng sử dụng ⇒ từ chối cả lệnh, không xoá ô nào — không lặng lẽ xoá ít hơn số ở hộp xác nhận (R-04-01-51).
                var stopped = StoppedRoomTypeMessage(roomTypes, DayPriceMessages.RoomTypeStoppedGridFormat);
                if (stopped != null)
                    return Reject<DayPriceWriteResultDTO>(stopped, nameof(DeleteDayPriceCommand.RoomTypeIds));

                var current = await LoadCellsAsync(context.PartnerGroupId, context.RoomTypeIds, context.From, context.To, tracked: true, ct);
                var targets = current.Values.Where(x => weekdays.Contains(x.Date.DayOfWeek)).OrderBy(x => x.RoomTypeId).ThenBy(x => x.Date).ToList();
                if (targets.Count == 0)
                    return Reject<DayPriceWriteResultDTO>(DayPriceMessages.NothingToDelete);
                // [Guard] Số ô đang có khác số người dùng đã xác nhận (người khác vừa ghi / xoá) ⇒ không xoá ô nào (R-04-01-27).
                if (command.ExpectedCount is { } expected && expected != targets.Count)
                    return Reject<DayPriceWriteResultDTO>(DayPriceMessages.PriceChanged);

                var references = new List<DayPriceReferenceCountDTO>();
                foreach (var batch in targets.Select(x => x.Id).Chunk(DayPriceRules.ReferenceBatchSize))
                    references.AddRange(await _referenceCounter.CountAsync(batch, ct));
                // [Guard] Còn bản ghi tham chiếu ⇒ từ chối cả lệnh, nêu bảng và số lượng (R-04-01-28, IN_USE).
                var inUse = InUseMessage(references);
                if (inUse != null)
                    return Reject<DayPriceWriteResultDTO>(inUse);

                var changes = targets.Select(x => new DayPriceChange(x, x.Price, x.IsNET, null, null)).ToList();
                foreach (var cell in targets)
                    _repository.Delete(cell);
                await _repository.SaveChangesAsync(ct);
                await WriteChangeLogsAsync(changes, roomTypes, group.Name, ct);
                var deletedFrom = targets.Min(x => x.Date);
                var deletedTo = targets.Max(x => x.Date);
                await _logService.AddLogAsync(0, DayPriceChangeLog.DeleteSummary(targets.Count, group.Name, deletedFrom, deletedTo));
                await PublishPriceChangedAsync(targets.Select(x => x.RoomTypeId), context.PartnerGroupId, deletedFrom, deletedTo, ct);

                return APIResponseWith<DayPriceWriteResultDTO>.StatusOk(new DayPriceWriteResultDTO { DeletedCount = targets.Count });
            }, IsolationLevel.ReadCommitted, ct);
        }
        catch (HotelReferenceNotFoundException)
        {
            return Reject<DayPriceWriteResultDTO>(DayPriceMessages.ReferenceInvalid);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Ô bị người khác đổi / xoá giữa lúc nạp và lúc xoá ⇒ không xoá ô nào, yêu cầu tìm kiếm lại.
            return Reject<DayPriceWriteResultDTO>(DayPriceMessages.PriceChanged);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (xoá giá ngày tranh khoá với lượt ghi giá ngày khác): SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ báo «thử lại», không phải lỗi hệ thống (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03).
            _logger.LogInformation("Deadlock khi xoá giá ngày — giao dịch đã huỷ, báo người dùng thử lại.");
            return Reject<DayPriceWriteResultDTO>(ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<DayPriceWriteResultDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: kiểm các ô của lệnh Áp dụng — nằm trong ngữ cảnh, không lặp (R-04-01-19), giá mới và giá lúc Tìm kiếm (khi có) hợp lệ (R-04-01-8). Tham số: <paramref name="cells"/> — ô gửi lên; <paramref name="context"/> — ngữ cảnh.
    /// Trả về: <c>null</c> khi đạt, hoặc (thông điệp, khoá trường). Tác dụng phụ: không.
    /// </summary>
    private static (string Message, string? Field)? CheckCells(List<DayPriceCellCommand> cells, DayPriceContext context)
    {
        var roomTypeIds = context.RoomTypeIds.ToHashSet();
        var seen = new HashSet<(int, DateTime)>();
        foreach (var cell in cells)
        {
            if (cell is null || cell.Date is not { } date || date.Date < context.From || date.Date > context.To
                || !roomTypeIds.Contains(cell.RoomTypeId) || !seen.Add((cell.RoomTypeId, date.Date)))
                return (DayPriceMessages.ContextMismatch, null);
            if (cell.NewPrice is not { } price || !DayPriceRules.IsValidPrice(price))
                return (DayPriceMessages.PriceInvalid, nameof(DayPriceCellCommand.NewPrice));
            if (cell.OldPrice is { } old && !DayPriceRules.IsValidPrice(old))
                return (DayPriceMessages.PriceInvalid, nameof(DayPriceCellCommand.OldPrice));
        }

        return null;
    }

    /// <summary>Hàm làm gì: ô đã đổi so với lúc Tìm kiếm chưa — lúc đó trống mà nay đã có bản ghi, hoặc lúc đó có giá mà nay không còn / khác giá (R-04-01-25).</summary>
    private static bool IsStale(DayPriceCellCommand item, IReadOnlyDictionary<(int RoomTypeId, DateTime Date), TicketPriceForDay> current)
    {
        var exists = current.TryGetValue((item.RoomTypeId, item.Date!.Value.Date), out var cell);
        return item.OldPrice is { } old ? !exists || cell!.Price != old : exists;
    }

    /// <summary>Hàm làm gì: thông điệp IN_USE cộng gộp theo bảng; <c>null</c> khi tổng bằng 0.</summary>
    private static string? InUseMessage(IEnumerable<DayPriceReferenceCountDTO> references)
    {
        var byTable = references.Where(x => x.Count > 0).GroupBy(x => x.TableName).Select(g => (Table: g.Key, Count: g.Sum(x => x.Count))).ToList();
        return byTable.Count == 0
            ? null
            : string.Format(DayPriceMessages.InUseFormat, byTable.Sum(x => x.Count), string.Join(", ", byTable.Select(x => $"{x.Table}: {x.Count}")));
    }
}
