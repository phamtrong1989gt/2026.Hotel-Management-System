using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần GHI của <see cref="StockTransferService"/> — K58 <c>TransferStock</c>. Thứ tự (F-12-07 luồng chính bước 5–10, R-12-07-9 / 16…19): hình dạng <c>RequestId</c> → tra <c>RequestId</c> → <c>ERR-INPUT</c> →
/// giao dịch TX-28 { khoá chia sẻ <c>TimeSystem</c> + đọc lại ngày → khoá độc quyền <c>Product</c> → sản phẩm → kho nguồn → kho đích → hai kho khác nhau → số lượng → ghi chú → tồn S so <c>ExpectedStock</c> → S đủ →
/// phiếu → dòng Export → dòng Import (EV-13 sau mỗi dòng còn âm) → nhật ký → <c>CommandRequest</c> OK }. CHỈ <c>OK</c> và <c>ERR-STATE</c> được lưu theo <c>RequestId</c>.
/// </summary>
public partial class StockTransferService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] <c>ERR-STATE</c> được lưu SAU khi giao dịch TX-28 đóng (giao dịch riêng; chưa ghi gì). Chờ khoá quá <c>(GateRunTimeoutSeconds ?? 60) + 5</c> giây ⇒ <c>ERR-BUSY</c>, không lưu.
    /// Hai lần gửi song song cùng <c>RequestId</c>: bên thua nhận lại kết quả ĐÃ LƯU của bên thắng. Giao dịch chạy mức <c>ReadCommitted</c> — việc tuần tự hoá do gợi ý khoá của <see cref="IStockTransferRowLock"/> giữ tới hết giao dịch.
    /// </remarks>
    public async Task<APIResponse<StockTransferSaveResultDTO>> CreateStockTransfer(CreateStockTransferCommand model, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<StockTransferSaveResultDTO>(requestId);
            if (shape is not null)
                return shape;

            var replay = await _guard.ReplayAsync<StockTransferSaveResultDTO>(requestId, StockTransferRules.MsgStateFallback, result => RebuildAsync(result, ct), ct);
            if (replay is not null)
                return replay;

            // [Guard] Thiếu / sai ngày hệ thống hoặc thiếu tồn đã hiện ⇒ ERR-INPUT, TRƯỚC khi lấy khoá (R-12-07-16 / 18).
            if (!StockTransferRules.TryParseBusinessDate(model.ExpectedDate, out var expectedDate) || model.ExpectedStock is not { } expectedStock)
                return Reject(StockTransferRules.CodeErrInput, StockTransferRules.MsgErrInput);

            var lockTimeout = await LockTimeoutAsync(ct);
            var attempt = await _transaction.ExecuteInTransactionAsync(
                () => RunTransferAsync(requestId, model, expectedDate, expectedStock, lockTimeout, ct),
                IsolationLevel.ReadCommitted, ct);
            if (attempt.Response is not null)
                return attempt.Response;

            var rejected = await _guard.RejectStateAsync<StockTransferSaveResultDTO>(requestId, StockTransferRules.ReasonStockChanged, attempt.StateMessage, ct, result => RebuildAsync(result, ct));
            if (rejected.Data is { ResultCode: CommandRequestGuard.CodeErrState } data)
                data.CurrentSourceStock = attempt.CurrentStock;
            return rejected;
        }
        catch (StockTransferLockTimeoutException ex)
        {
            _logger.LogWarning(ex, "Chuyển kho: chờ khoá TX-28 quá hạn");
            return Reject(StockTransferRules.CodeErrBusy, StockTransferRules.MsgErrBusy);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return await ConflictAsync(requestId, ex, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockTransferSaveResultDTO>(ex); }
    }

    /// <summary>Thân giao dịch TX-28: mọi từ chối trả về TRƯỚC khi ghi bất cứ dòng nào (giao dịch rỗng); lỗi ghi ném ra để hoàn cả giao dịch.</summary>
    private async Task<TransferAttempt> RunTransferAsync(
        string requestId, CreateStockTransferCommand model, DateTime expectedDate, decimal expectedStock, TimeSpan lockTimeout, CancellationToken ct)
    {
        // Khoá 1 (R-12-07-17): chia sẻ hàng TimeSystem TRƯỚC TIÊN, đọc lại ngày hệ thống dưới khoá.
        var lockedDate = await _rowLock.LockSystemDateAsync(lockTimeout, ct);
        if (lockedDate is not { } current)
            return Stop(StockTransferRules.CodeNoSystemDate, StockTransferRules.MsgNoSystemDate);
        var day = current.Date;
        if (day != expectedDate)
        {
            var changed = Reject(StockTransferRules.CodeErrDay, StockTransferRules.DayChangedMessage(expectedDate, day));
            changed.Data.SystemDate = day;
            return new TransferAttempt(changed);
        }

        if (model.ProductId is not > 0)
            return StopAt(nameof(model.ProductId), StockTransferRules.MsgProductRequired);

        // Khoá 2: độc quyền hàng Product — hai lệnh cùng sản phẩm ghi lần lượt; tồn nguồn tính DƯỚI khoá này.
        await _rowLock.LockProductAsync(model.ProductId.Value, lockTimeout, ct);
        var product = await _products.GetByIdAsync(model.ProductId.Value, cancellationToken: ct);   // khách sạn khác ⇒ HotelAccessDeniedException (403)
        if (product == null)
            return StopAt(nameof(model.ProductId), ResponseMessages.NotFound);
        if (!product.UseWarehouse)
            return StopAt(nameof(model.ProductId), StockTransferRules.MsgProductNotTracked);
        if (!product.Status)
            return StopAt(nameof(model.ProductId), StockTransferRules.MsgProductInactive);

        // Kho: truy vấn THEO ĐIỀU KIỆN trên repository có phạm vi ⇒ kho khách sạn khác không thấy ⇒ đúng câu theo ô (R-12-07-5 / 6).
        if (model.FromWarehouseId is not > 0)
            return StopAt(nameof(model.FromWarehouseId), StockTransferRules.MsgSourceRequired);
        var fromId = model.FromWarehouseId.Value;
        var source = await _warehouses.FirstOrDefaultAsync(x => x.Id == fromId, cancellationToken: ct);
        if (source == null)
            return StopAt(nameof(model.FromWarehouseId), StockTransferRules.MsgSourceInvalid);   // kho nguồn ĐÃ NGỪNG vẫn chuyển được

        if (model.ToWarehouseId is not > 0)
            return StopAt(nameof(model.ToWarehouseId), StockTransferRules.MsgTargetRequired);
        var toId = model.ToWarehouseId.Value;
        var target = await _warehouses.FirstOrDefaultAsync(x => x.Id == toId, cancellationToken: ct);
        if (target is not { IsActive: true })
            return StopAt(nameof(model.ToWarehouseId), StockTransferRules.MsgTargetInvalid);

        if (source.Id == target.Id)
            return StopAt(nameof(model.ToWarehouseId), StockTransferRules.MsgSameWarehouse);

        var quantityError = StockTransferRules.CheckQuantity(model.Quantity);
        if (quantityError is not null)
            return StopAt(nameof(model.Quantity), quantityError);
        var quantity = model.Quantity!.Value;

        var note = StockTransferRules.CleanNote(model.Note);
        if (note is { Length: > StockTransferRules.NoteMaxLength })
            return StopAt(nameof(model.Note), StockTransferRules.MsgNoteTooLong);

        var stock = await StockAsync(product.Id, source.Id, day, ct);
        if (stock != expectedStock)
            return new TransferAttempt(null, StockTransferRules.StockChangedMessage(product.Name, source.Name, expectedStock, stock), stock);

        var unitName = await UnitNameAsync(product.UnitId, ct);
        if (stock < quantity)
            return StopAt(nameof(model.Quantity), StockTransferRules.InsufficientMessage(stock, unitName, quantity));

        var transfer = new StockTransfer
        {
            FromWarehouseId = source.Id,
            ToWarehouseId = target.Id,
            ProductId = product.Id,
            Quantity = quantity,
            Date = day,
            Note = note,
            CreatedDate = AppClock.Now,
            CreatedUser = _currentUser.UserId,
        };
        // Id chỉ có SAU lần lưu đầu → phiếu + hai dòng kho + nhật ký + CommandRequest = nhiều commit trong MỘT giao dịch (luật L1). HotelId do repository có phạm vi đóng dấu (A-83).
        await _repository.AddAsync(transfer, ct);
        await _repository.SaveChangesAsync(ct);

        // R-12-07-14: dòng Export ở kho nguồn ghi TRƯỚC, dòng Import ở kho đích ghi SAU.
        await WriteMovementAsync(transfer, source.Id, EStockMovementType.Export, ct);
        await WriteMovementAsync(transfer, target.Id, EStockMovementType.Import, ct);

        await _logService.AddLogAsync(transfer.Id, TransferLogText(transfer, product, source, target, unitName));

        var dto = ToStoredDto(transfer);
        await HydrateAsync([dto], ct);
        var saved = new StockTransferSaveResultDTO { Transfer = dto, UnitName = unitName, ResultCode = CommandRequestGuard.CodeOk };
        await _guard.StoreOkAsync(requestId, SerializeForStore(transfer), ct);
        return new TransferAttempt(APIResponseWith<StockTransferSaveResultDTO>.StatusOk(saved));
    }

    /// <summary>Ghi MỘT dòng sổ kho rồi tính tồn của (kho, sản phẩm) trong cùng giao dịch; còn âm ⇒ phát EV-13 (R-12-07-15, -22).</summary>
    private async Task WriteMovementAsync(StockTransfer transfer, int warehouseId, EStockMovementType type, CancellationToken ct)
    {
        var movement = new StockMovement
        {
            ProductId = transfer.ProductId,
            WarehouseId = warehouseId,
            Type = type,
            Quantity = transfer.Quantity,
            Date = transfer.Date,
            ReferenceTransactionItemId = null,
            TransferId = transfer.Id,
            Note = StockTransferRules.MovementNote(transfer.Id, transfer.Note),
            CreatedDate = transfer.CreatedDate,
            CreatedUser = transfer.CreatedUser,
        };
        await _movements.AddAsync(movement, ct);
        await _movements.SaveChangesAsync(ct);

        var after = await StockAsync(transfer.ProductId, warehouseId, transfer.Date, ct);
        if (after < 0)
            await _events.PublishAsync(new StockNegativeEvent(transfer.HotelId, transfer.ProductId, warehouseId, after, transfer.Date, movement.Id), ct);
    }

    /// <summary>Thời hạn chờ khoá (R-12-07-17): CF-31 <c>Hotel.GateRunTimeoutSeconds</c> (trống = 60) cộng 5 giây — MOD-12 không đặt thời hạn riêng.</summary>
    private async Task<TimeSpan> LockTimeoutAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
        return TimeSpan.FromSeconds((hotel?.GateRunTimeoutSeconds ?? HotelDefaults.GateRunTimeoutSeconds) + StockTransferRules.LockGraceSeconds);
    }

    /// <summary>Lần ghi bị vỡ khoá duy nhất (lần gửi song song cùng <c>RequestId</c> đã thắng) ⇒ phát lại kết quả đã lưu; không có thì lỗi chung.</summary>
    private async Task<APIResponse<StockTransferSaveResultDTO>> ConflictAsync(string requestId, DbUpdateException error, CancellationToken ct)
    {
        try
        {
            return await _guard.ReplayAsync<StockTransferSaveResultDTO>(requestId, StockTransferRules.MsgStateFallback, result => RebuildAsync(result, ct), ct)
                ?? _logger.LogErrorAndReturn<StockTransferSaveResultDTO>(error);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockTransferSaveResultDTO>(ex); }
    }

    /// <summary>Dựng lại phần KHÔNG lưu của kết quả cũ (tên sản phẩm, kho, người tạo, đơn vị tính).</summary>
    private async Task RebuildAsync(StockTransferSaveResultDTO result, CancellationToken ct)
    {
        if (result.Transfer is not { } transfer)
            return;
        await HydrateAsync([transfer], ct);
        var product = await _products.FirstOrDefaultAsync(x => x.Id == transfer.ProductId, cancellationToken: ct);
        if (product != null)
            result.UnitName = await UnitNameAsync(product.UnitId, ct);
    }

    /// <summary>Phần nghiệp vụ của phiếu để lưu theo RequestId (không kèm tên).</summary>
    private static StockTransferDTO ToStoredDto(StockTransfer transfer) => new()
    {
        Id = transfer.Id, Date = transfer.Date, ProductId = transfer.ProductId, FromWarehouseId = transfer.FromWarehouseId, ToWarehouseId = transfer.ToWarehouseId,
        Quantity = transfer.Quantity, Note = transfer.Note, CreatedDate = transfer.CreatedDate, CreatedUser = transfer.CreatedUser,
    };

    /// <summary>JSON lưu ở <c>CommandRequest.ResultJson</c>: CHỈ Id + trường nghiệp vụ (tên và người tạo dựng lại khi phát lại).</summary>
    private static string SerializeForStore(StockTransfer transfer)
        => CommandRequestGuard.Serialize(new StockTransferSaveResultDTO { Transfer = ToStoredDto(transfer), ResultCode = CommandRequestGuard.CodeOk });

    /// <summary>Dòng nhật ký thao tác <c>TransferStock</c> (R-12-07-29) — không chép ghi chú.</summary>
    private static string TransferLogText(StockTransfer transfer, Product product, Warehouse source, Warehouse target, string unitName)
        => $"TransferStock: chuyển {StockTransferRules.FormatQuantity(transfer.Quantity)} {unitName} sản phẩm {ChangeLogText.Quote(product.Name)} ({product.Code}) "
           + $"từ kho {ChangeLogText.Quote(source.Name)} sang kho {ChangeLogText.Quote(target.Name)}, ngày {StockTransferRules.FormatDate(transfer.Date)} (phiếu {transfer.Id})";

    /// <summary>Phong bì từ chối mang mã kết quả.</summary>
    private static APIResponse<StockTransferSaveResultDTO> Reject(string code, string message)
    {
        var response = APIResponseWith<StockTransferSaveResultDTO>.WithMessage(false, message);
        response.Data = new StockTransferSaveResultDTO { ResultCode = code };
        return response;
    }

    /// <summary>Dừng giao dịch với một mã từ chối, không ghi gì.</summary>
    private static TransferAttempt Stop(string code, string message) => new(Reject(code, message));

    /// <summary>Dừng giao dịch với lỗi gắn vào một ô, không ghi gì.</summary>
    private static TransferAttempt StopAt(string field, string message)
        => new(APIResponseWith<StockTransferSaveResultDTO>.WithMessage(false, message, field));

    /// <summary>Kết cục của thân giao dịch: có phản hồi (đã ghi hoặc từ chối), HOẶC lệch tồn cần lưu <c>ERR-STATE</c> ở giao dịch riêng.</summary>
    private sealed record TransferAttempt(APIResponse<StockTransferSaveResultDTO>? Response, string StateMessage = "", decimal CurrentStock = 0);
}
