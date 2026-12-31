using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using PTCore.Application;
using PTCore.AspNetCore;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Các việc người dùng làm trên đơn (R-16-07-14…18): Thử lại · Áp dù hết phòng · Đã xử lý tay · Bỏ qua. Việc nào cũng «nhận» đơn trước
/// (<see cref="IChannelOrderApplier.ClaimAsync"/>) nên hai người bấm cùng lúc thì người sau nhận «Đơn đã được xử lý, tải lại».
/// </summary>
public sealed partial class ChannelOrderService
{
    public const string MsgReasonRequired = "Nhập lý do (tối đa 200 ký tự)";
    public const string MsgBookingCodeRequired = "Nhập mã đặt phòng tương ứng";
    public const string MsgSwitchedOff = "Hotel Link đang tắt, bật lại rồi thử";
    public const string MsgTestMode = "Đang ở chế độ Chạy thử, đơn chưa được ghi vào đặt phòng";
    public const string MsgCannotOverbook = "Chỉ đơn đang vướng hết phòng và chưa có đặt phòng mới áp dù hết phòng được";
    public const string MsgNotLatest = "Đơn đã có bản mới hơn, xử lý ở bản mới";
    public const string MsgWillRetry = "Chưa áp được, hệ thống sẽ tự thử lại";

    private static readonly EChannelOrderStatus[] _actionable = [EChannelOrderStatus.NeedAction, EChannelOrderStatus.Failed];

    public async Task<APIResponse<ChannelOrderActionDTO>> Retry(ChannelOrderActionCommand command, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(command);
            var (order, error) = await ActionableAsync(command.Id, ct);
            if (error is not null)
                return Reject<ChannelOrderActionDTO>(error);
            if (!await IsSwitchedOnAsync(ct))
                return Reject<ChannelOrderActionDTO>(MsgSwitchedOff);
            if ((await _connections.GetRowAsync(ct))?.Mode != EChannelMode.Live)
                return Reject<ChannelOrderActionDTO>(MsgTestMode);
            if (!await _applier.ClaimAsync(order!.Id, _actionable, _currentUser.UserId, true, ct))
                return Reject<ChannelOrderActionDTO>(ChannelOrderReasons.MsgHandled);
            await NoteAsync(order.Id, ChannelOrderActions.Retry, null, ct);
            return Applied(await _applier.ApplyClaimedAsync(order.Id, _currentUser.UserId, null, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ChannelOrderActionDTO>(ex); }
    }

    public async Task<APIResponse<ChannelOrderActionDTO>> ApplyOverbook(ChannelOrderReasonCommand command, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(command);
            if (ReasonOf(command.Reason) is not { } reason)
                return Reject<ChannelOrderActionDTO>(MsgReasonRequired, nameof(command.Reason));
            var (order, error) = await ActionableAsync(command.Id, ct);
            if (error is not null)
                return Reject<ChannelOrderActionDTO>(error);
            if (!CanOverbook(order!) || (await _gateway.FindByOnlineCodeAsync(order!.ChannelOrderCode, ct)).Count > 0)
                return Reject<ChannelOrderActionDTO>(MsgCannotOverbook);
            if (!await IsSwitchedOnAsync(ct))
                return Reject<ChannelOrderActionDTO>(MsgSwitchedOff);
            if ((await _connections.GetRowAsync(ct))?.Mode != EChannelMode.Live)
                return Reject<ChannelOrderActionDTO>(MsgTestMode);
            if (!await _applier.ClaimAsync(order!.Id, [EChannelOrderStatus.NeedAction], _currentUser.UserId, true, ct))
                return Reject<ChannelOrderActionDTO>(ChannelOrderReasons.MsgHandled);
            return Applied(await _applier.ApplyClaimedAsync(order.Id, _currentUser.UserId, reason, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ChannelOrderActionDTO>(ex); }
    }

    public async Task<APIResponse<bool>> MarkHandled(ChannelOrderHandleCommand command, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(command);
            if (ReasonOf(command.Reason) is not { } reason)
                return Reject<bool>(MsgReasonRequired, nameof(command.Reason));
            var (order, error) = await ActionableAsync(command.Id, ct);
            if (error is not null)
                return Reject<bool>(error);
            var needsBooking = order!.NotificationType != EChannelNotificationType.Cancelled;
            var bookingCode = Trim(command.BookingCode);
            if (needsBooking && bookingCode is null)
                return Reject<bool>(MsgBookingCodeRequired, nameof(command.BookingCode));
            if (!await HoldAsync(order.Id, ct))
                return Reject<bool>(ChannelOrderReasons.MsgHandled);

            int? reservationId = null;
            if (needsBooking)
            {
                ChannelReservationGatewayResult? link = null;
                try
                {
                    link = await _gateway.LinkAsync(order.ChannelOrderCode, order.VersionHash, bookingCode!, ct);
                }
                finally
                {
                    if (link is not { Ok: true })
                        await ReleaseAsync(order.Id);   // không gắn được (hoặc lỗi giữa chừng): đơn giữ nguyên trạng thái
                }

                if (!link.Ok)
                    return Reject<bool>(link.Message ?? ChannelOrderReasons.MsgSystemError, nameof(command.BookingCode));
                reservationId = link.ReservationId;
            }

            var closed = await CloseAsync(order.Id, x =>
            {
                x.Status = EChannelOrderStatus.Handled;
                x.ReservationId = reservationId ?? x.ReservationId;
            }, ChannelOrderActions.Handled, reason, ct);
            return closed ? APIResponseWith<bool>.StatusOk(true, "Đã đánh dấu xử lý tay") : Reject<bool>(ChannelOrderReasons.MsgHandled);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<bool>(ex); }
    }

    public async Task<APIResponse<bool>> Ignore(ChannelOrderReasonCommand command, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(command);
            if (ReasonOf(command.Reason) is not { } reason)
                return Reject<bool>(MsgReasonRequired, nameof(command.Reason));
            var (order, error) = await ActionableAsync(command.Id, ct);
            if (error is not null)
                return Reject<bool>(error);
            if (!await HoldAsync(order!.Id, ct))
                return Reject<bool>(ChannelOrderReasons.MsgHandled);
            var closed = await CloseAsync(order.Id, x => x.Status = EChannelOrderStatus.Ignored, ChannelOrderActions.Ignored, reason, ct);
            return closed ? APIResponseWith<bool>.StatusOk(true, "Đã bỏ qua đơn") : Reject<bool>(ChannelOrderReasons.MsgHandled);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<bool>(ex); }
    }

    /// <summary>Công tắc Hotel Link của khách sạn — cùng điều kiện job dùng để áp đơn.</summary>
    private async Task<bool> IsSwitchedOnAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        return await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct) is { Status: true, ChannelSyncEnabled: true };
    }

    private async Task<(ChannelOrder? Order, string? Error)> ActionableAsync(int id, CancellationToken ct)
    {
        _orders.ResetTracking();
        var order = await _orders.FirstOrDefaultAsync(x => x.Id == id, cancellationToken: ct);
        if (order is null)
            return (null, MsgNotFound);
        if (!ChannelOrderRules.IsPending(order.Status))
            return (null, ChannelOrderReasons.MsgHandled);
        var code = order.ChannelOrderCode;
        return await _orders.AnyAsync(x => x.ChannelOrderCode == code && x.Id > id && x.Status != EChannelOrderStatus.Superseded && x.Status != EChannelOrderStatus.TestOnly, cancellationToken: ct)
            ? (null, MsgNotLatest)
            : (order, null);
    }

    /// <summary>Đóng đơn đang giữ; <c>false</c> = đơn đã bị lượt khác đổi (bản mới hơn vừa về).</summary>
    private async Task<bool> CloseAsync(int orderId, Action<ChannelOrder> change, string? action, string? note, CancellationToken ct, bool holding = false)
    {
        _orders.ResetTracking();
        try
        {
            var order = await _orders.FirstOrDefaultAsync(x => x.Id == orderId, false, ct);
            if (order is null || !ChannelOrderRules.IsPending(order.Status))
                return false;
            if (holding && order.NextAttemptAt > AppClock.Now)
                return false;
            order.NextAttemptAt = null;
            change(order);
            order.UpdatedDate = AppClock.Now;
            order.UpdatedUser = _currentUser.UserId;
            if (action is not null)
                await _events.AddAsync(Event(orderId, action, note), ct);
            await _orders.SaveChangesAsync(ct);
            // «Đã xử lý tay» / «Bỏ qua» nhả chỗ đang giữ ⇒ đẩy lại các đêm của đơn.
            if (action is not null)
                await _stockQueue.EnqueueOrdersAsync([orderId], ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
        finally
        {
            _orders.ResetTracking();
        }
    }

    /// <summary>Giữ đơn cho MỘT người đang xử lý mà KHÔNG đổi trạng thái — tiến trình chết giữa chừng thì job cũng không tự áp.</summary>
    private async Task<bool> HoldAsync(int orderId, CancellationToken ct)
    {
        var now = AppClock.Now;
        return await CloseAsync(orderId, x => x.NextAttemptAt = now.Add(ChannelOrderRules.ClaimDuration), null, null, ct, holding: true);
    }

    private Task<bool> ReleaseAsync(int orderId) => CloseAsync(orderId, _ => { }, null, null, CancellationToken.None);

    private async Task NoteAsync(int orderId, string action, string? note, CancellationToken ct)
    {
        await _events.AddAsync(Event(orderId, action, note), ct);
        await _events.SaveChangesAsync(ct);
        _orders.ResetTracking();
    }

    private ChannelOrderEvent Event(int orderId, string action, string? note)
        => new() { ChannelOrderId = orderId, Action = action, Note = note, CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId };

    private static string? ReasonOf(string? reason)
    {
        var text = Trim(reason);
        return text is null || text.Length > ChannelOrderRules.ReasonMaxLength ? null : text;
    }

    private static APIResponse<ChannelOrderActionDTO> Applied(ChannelOrderApplyResult result)
        => APIResponseWith<ChannelOrderActionDTO>.StatusOk(
            new ChannelOrderActionDTO { Status = result.Status, ReasonCode = result.ReasonCode, ReasonMessage = result.Message },
            result.Status switch
            {
                EChannelOrderStatus.Applied => "Đơn đã vào đặt phòng",
                EChannelOrderStatus.Pending => MsgWillRetry,
                _ => result.Message ?? MsgWillRetry,
            });
}
