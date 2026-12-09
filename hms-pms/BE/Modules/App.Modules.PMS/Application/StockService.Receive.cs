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
/// Phần GHI của <see cref="StockService"/> — K57 <c>ReceiveStock</c> (F-12-03). Thứ tự (luồng chính bước 4–9, R-12-03-12…15): hình dạng <c>RequestId</c> → tra <c>RequestId</c> → <c>ERR-INPUT</c> →
/// giao dịch TX-13 { khoá chia sẻ <c>TimeSystem</c> + đọc lại ngày → <c>ERR-DAY</c> → sản phẩm bắt buộc → khoá độc quyền <c>Product</c> → sản phẩm → kho → số lượng → ngày → ghi chú → dòng Import → EV-13? → nhật ký → <c>CommandRequest</c> OK }.
/// CHỈ <c>OK</c> được lưu theo <c>RequestId</c> (R-12-03-15).
/// </summary>
public partial class StockService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Chờ khoá quá <c>(GateRunTimeoutSeconds ?? 60) + 5</c> giây ⇒ <c>ERR-BUSY</c> (R-12-03-14); sản phẩm khách sạn khác ⇒ <c>HOTEL_MISMATCH</c> (R-12-03-2); mọi từ chối không ghi gì (R-12-03-24).
    /// Hai lần gửi song song cùng <c>RequestId</c>: bên thua nhận kết quả đã lưu của bên thắng (chỉ mục duy nhất của <c>CommandRequest</c>).
    /// </remarks>
    public async Task<APIResponse<StockReceiveResultDTO>> Receive(ReceiveStockCommand model, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<StockReceiveResultDTO>(requestId);
            if (shape is not null)
                return shape;

            var replay = await _guard.ReplayAsync<StockReceiveResultDTO>(requestId, StockRules.MsgStateFallback, result => RebuildAsync(result, ct), ct);
            if (replay is not null)
                return replay;

            // [Guard] Thiếu / sai ngày hệ thống hộp đã đọc ⇒ ERR-INPUT, TRƯỚC khi lấy khoá (R-12-03-12).
            if (!StockTransferRules.TryParseBusinessDate(model.ExpectedDate, out var expectedDate))
                return Reject(StockTransferRules.CodeErrInput, StockTransferRules.MsgErrInput);

            var lockTimeout = await LockTimeoutAsync(ct);
            return await _transaction.ExecuteInTransactionAsync(
                () => RunReceiveAsync(requestId, model, expectedDate, lockTimeout, ct),
                IsolationLevel.ReadCommitted, ct);
        }
        catch (StockTransferLockTimeoutException ex)
        {
            _logger.LogWarning(ex, "Nhập kho: chờ khoá TX-13 quá hạn");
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
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockReceiveResultDTO>(ex); }
    }

    /// <summary>Thân giao dịch TX-13: mọi từ chối trả về TRƯỚC khi ghi bất cứ dòng nào; lỗi ghi ném ra để hoàn cả giao dịch.</summary>
    private async Task<APIResponse<StockReceiveResultDTO>> RunReceiveAsync(string requestId, ReceiveStockCommand model, DateTime expectedDate, TimeSpan lockTimeout, CancellationToken ct)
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

        if (model.ProductId is not > 0)
            return RejectAt(nameof(model.ProductId), StockTransferRules.MsgProductRequired);

        // Khoá 2: độc quyền hàng Product — hai lệnh cùng sản phẩm ghi lần lượt, tồn / EV-13 của lệnh sau thấy lệnh trước.
        await _rowLock.LockProductAsync(model.ProductId.Value, lockTimeout, ct);
        var product = await _products.GetByIdAsync(model.ProductId.Value, cancellationToken: ct);   // khách sạn khác ⇒ HotelAccessDeniedException
        if (product == null)
            return RejectAt(nameof(model.ProductId), ResponseMessages.NotFound);
        if (!product.UseWarehouse)
            return RejectAt(nameof(model.ProductId), StockTransferRules.MsgProductNotTracked);
        if (!product.Status)
            return RejectAt(nameof(model.ProductId), StockTransferRules.MsgProductInactive);

        if (model.WarehouseId is not > 0)
            return RejectAt(nameof(model.WarehouseId), StockRules.MsgWarehouseRequired);
        var warehouseId = model.WarehouseId.Value;
        var warehouse = await _warehouses.FirstOrDefaultAsync(x => x.Id == warehouseId, cancellationToken: ct);   // có phạm vi ⇒ kho khách sạn khác không thấy
        if (warehouse is not { IsActive: true })
            return RejectAt(nameof(model.WarehouseId), StockRules.MsgWarehouseInvalid);

        var quantityError = StockRules.CheckQuantity(model.Quantity);
        if (quantityError is not null)
            return RejectAt(nameof(model.Quantity), quantityError);
        var quantity = model.Quantity!.Value;

        if (!string.IsNullOrWhiteSpace(model.Date) && (!StockTransferRules.TryParseBusinessDate(model.Date, out var sentDate) || sentDate != day))
            return RejectAt(nameof(model.Date), StockRules.DateNotSystemMessage(day));

        var note = StockTransferRules.CleanNote(model.Note);
        if (note is { Length: > StockTransferRules.NoteMaxLength })
            return RejectAt(nameof(model.Note), StockTransferRules.MsgNoteTooLong);

        var movement = new StockMovement
        {
            ProductId = product.Id,
            WarehouseId = warehouse.Id,
            Type = EStockMovementType.Import,
            Quantity = quantity,
            Date = day,
            ReferenceTransactionItemId = null,
            TransferId = null,
            Note = note,
            CreatedDate = AppClock.Now,
            CreatedUser = _currentUser.UserId,
        };
        // HotelId do repository có phạm vi đóng dấu (A-83) = khách sạn của sản phẩm (đã kiểm ở GetByIdAsync).
        await _movements.AddAsync(movement, ct);
        await _movements.SaveChangesAsync(ct);

        // R-12-03-16 / 17: tồn của (kho, sản phẩm) sau dòng ghi; còn âm ⇒ EV-13 (kể cả khi chính dòng nhập vừa làm tồn tăng).
        var after = (await _movements.GetStockByWarehouseAsync(product.Id, [warehouse.Id], day, ct)).GetValueOrDefault(warehouse.Id);
        if (after < 0)
            await _events.PublishAsync(new StockNegativeEvent(movement.HotelId, product.Id, warehouse.Id, after, day, movement.Id), ct);

        var unitName = await UnitNameAsync(product.UnitId, ct);
        await _logService.AddLogAsync(movement.Id, StockRules.ReceiveLogText(movement.Id, quantity, unitName, product.Name, product.Code, warehouse.Name, day));

        var dto = ToMovementDto<StockMovementDTO>(movement);
        await HydrateMovementsAsync([dto], ct);
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(new StockReceiveResultDTO { Movement = ToMovementDto<StockMovementDTO>(movement), StockAfter = after }), ct);
        return APIResponseWith<StockReceiveResultDTO>.StatusOk(new StockReceiveResultDTO { Movement = dto, UnitName = unitName, StockAfter = after });
    }

    /// <summary>Thời hạn chờ khoá (R-12-03-14): CF-31 <c>Hotel.GateRunTimeoutSeconds</c> (trống = 60) cộng 5 giây.</summary>
    private async Task<TimeSpan> LockTimeoutAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
        return TimeSpan.FromSeconds((hotel?.GateRunTimeoutSeconds ?? HotelDefaults.GateRunTimeoutSeconds) + StockTransferRules.LockGraceSeconds);
    }

    /// <summary>Lần ghi bị vỡ khoá duy nhất (lần gửi song song cùng <c>RequestId</c> đã thắng) ⇒ phát lại kết quả đã lưu; không có thì lỗi chung.</summary>
    private async Task<APIResponse<StockReceiveResultDTO>> ConflictAsync(string requestId, DbUpdateException error, CancellationToken ct)
    {
        try
        {
            return await _guard.ReplayAsync<StockReceiveResultDTO>(requestId, StockRules.MsgStateFallback, result => RebuildAsync(result, ct), ct)
                ?? _logger.LogErrorAndReturn<StockReceiveResultDTO>(error);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockReceiveResultDTO>(ex); }
    }

    /// <summary>Dựng lại phần KHÔNG lưu của kết quả cũ (tên sản phẩm, kho, người tạo, đơn vị tính).</summary>
    private async Task RebuildAsync(StockReceiveResultDTO result, CancellationToken ct)
    {
        if (result.Movement is not { } movement)
            return;
        await HydrateMovementsAsync([movement], ct);
        var product = await _products.FirstOrDefaultAsync(x => x.Id == movement.ProductId, cancellationToken: ct);
        if (product != null)
            result.UnitName = await UnitNameAsync(product.UnitId, ct);
    }

    /// <summary>Từ chối KHÔNG lưu theo <c>RequestId</c>: <c>Status = false</c> + <c>Data.ResultCode</c> = mã (R-12-03-15).</summary>
    private static APIResponse<StockReceiveResultDTO> Reject(string code, string message)
    {
        var response = APIResponseWith<StockReceiveResultDTO>.WithMessage(false, message);
        response.Data = new StockReceiveResultDTO { ResultCode = code };
        return response;
    }

    /// <summary>Từ chối theo ô (thông điệp dưới ô nhập) — không lưu theo <c>RequestId</c>.</summary>
    private static APIResponse<StockReceiveResultDTO> RejectAt(string field, string message)
        => APIResponseWith<StockReceiveResultDTO>.WithMessage(false, message, field);
}
