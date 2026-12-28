using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Điểm nối hẹp <see cref="IFolioCancelFeePoster"/> (A-113 mục 4): ghi phí huỷ của MOD-06 trong TX-05 của Folio.</summary>
public partial class FolioService : IFolioCancelFeePoster
{
    private const decimal MaxCancelFee = 9_999_999_999_999m;
    private const string CodeFeeAmountInvalid = "FEE_AMOUNT_INVALID";
    private const string CodeFeeBindingMissing = "FEE_BINDING_MISSING";
    private const string CodeHoldNoFee = "HOLD_NO_FEE";
    private const string MsgFeeAmountInvalid = "Phí huỷ phải là số nguyên đồng từ 1 đến 9.999.999.999.999";
    private const string MsgFeeBindingMissing = "Khách sạn chưa cấu hình dịch vụ Phí huỷ phòng";
    private const string MsgHoldNoFee = "Đơn tạm giữ huỷ không tính phí huỷ";

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-06-08-10…14, R-06-08-28: tra <c>RequestId</c> → kiểm hình dạng (ExpectedDate, số tiền nguyên 1…9.999.999.999.999 — R-06-08-13) → TX-05 { khoá <c>TimeSystem</c> chia sẻ → so <c>ExpectedDate</c> → khoá đơn ĐỘC QUYỀN (A-238) →
    /// phòng-đơn thuộc đơn và đang Booked (khác ⇒ <c>ERR-STATE</c>) → đơn KHÔNG tạm giữ (<c>HOLD_NO_FEE</c>) → khách sạn đã gán <c>CANCEL_FEE</c> cho dịch vụ đang Sử dụng (<c>FEE_BINDING_MISSING</c>) → bill đích hợp lệ (CF-08, không trang 100)
    /// → giao dịch Revenue số lượng 1, giá = phí (dịch vụ IsNET ⇒ Total = phí), ghi chú «Phí huỷ phòng [BookingReference]», <c>UseReservationRoomId</c> = phòng-đơn bị huỷ → nhật ký <c>ChargeCancelFee</c> → <c>CommandRequest</c> OK }.
    /// [Side-effect] INSERT <c>Transaction</c>, <c>adm.Log</c>, <c>CommandRequest</c>; KHÔNG đổi phòng-đơn (huỷ là lệnh riêng của MOD-06).
    /// </remarks>
    public Task<APIResponse<FolioPostResultDTO>> PostCancelFeeAsync(FolioCancelFeeRequest request, CancellationToken ct = default)
        => ExecuteAsync<FolioPostResultDTO>(request.RequestId, () => ValidateCancelFee(request), timeout => RunPostCancelFeeAsync(request, timeout, ct), ct);

    /// <inheritdoc />
    public async Task<decimal> QuoteCancelFeeTotalAsync(decimal fee, CancellationToken ct = default)
    {
        var binding = await _bindings.FirstOrDefaultAsync(x => x.BindingCode == FolioRules.BindingCancelFee, cancellationToken: ct);
        var service = binding is null ? null : await _services.FirstOrDefaultAsync(x => x.Id == binding.ServiceId, cancellationToken: ct);
        return service is null ? fee : FolioMath.Compute(fee, 1, 0, 0, service.TaxRate, service.ServiceCharge, service.IsNET).Total;
    }

    private static APIResponse<FolioPostResultDTO>? ValidateCancelFee(FolioCancelFeeRequest r)
    {
        if (ValidateExpectedDate<FolioPostResultDTO>(r.ExpectedDate) is { } input)
            return input;
        if (r.FeeAmount is not { } fee || fee < 1 || fee > MaxCancelFee || !FolioRules.IsWhole(fee))
            return Reject<FolioPostResultDTO>(CodeFeeAmountInvalid, MsgFeeAmountInvalid);
        if (r.Page is null)
            return RejectField<FolioPostResultDTO>(nameof(r.Page), FolioRules.MsgPageInvalid);
        return null;
    }

    private async Task<FolioAttempt<FolioPostResultDTO>> RunPostCancelFeeAsync(FolioCancelFeeRequest r, TimeSpan timeout, CancellationToken ct)
    {
        var requestId = CommandRequestGuard.Normalize(r.RequestId);
        // Khoá đơn ĐỘC QUYỀN: đọc phí đã ghi rồi mới ghi, hai mã gửi khác nhau không cùng lọt (R-06-11-16).
        var (context, date, stop) = await BeginAsync<FolioPostResultDTO>(r.ReservationId, r.ExpectedDate, timeout, ct);
        if (stop is not null)
            return FolioAttempt<FolioPostResultDTO>.Done(stop);
        var ctx = context!;

        var room = ctx.Rooms.FirstOrDefault(x => x.Id == r.ReservationRoomId);
        if (room is null)
            return Stop(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);
        if (room.Status != EReservationRoomStatus.Booked)
            return FolioAttempt<FolioPostResultDTO>.State(FolioRules.ReasonStateChanged, FolioRules.MsgStateFallback);   // R-06-08-11: phòng-đơn đã thuộc nhóm Cuối ⇒ chỉ XF-22
        if (ctx.Reservation.IsHold)
            return Stop(CodeHoldNoFee, MsgHoldNoFee);   // R-06-08-28

        var charged = (await _transactions.SearchAsync(x => x.ReservationId == ctx.Reservation.Id && x.UseReservationRoomId == room.Id && x.BindingCode == FolioRules.BindingCancelFee
            && x.Page != FolioRules.CancelledPage, null, x => x.Total, ct)).Sum();
        if (charged != 0)
            return Stop(FolioRules.CodeFeeAlreadyCharged, FolioRules.MsgFeeAlreadyCharged(charged));   // R-06-11-16: một phòng-đơn một phí còn hiệu lực

        var binding = await _bindings.FirstOrDefaultAsync(x => x.BindingCode == FolioRules.BindingCancelFee, cancellationToken: ct);
        var service = binding is null ? null : await _services.FirstOrDefaultAsync(x => x.Id == binding.ServiceId, cancellationToken: ct);
        if (service is not { Status: true })
            return Stop(CodeFeeBindingMissing, MsgFeeBindingMissing);   // R-06-08-12

        var (maxPage, _) = await LimitsAsync(ct);
        var page = r.Page!.Value;
        if (CheckTarget(ctx, r.FolioReservationRoomId, page, maxPage) is { } blocked)
            return StopWith(blocked);
        if (await InvoiceLockedTargetAsync(ctx.Reservation.Id, r.FolioReservationRoomId, page, ct) is { } invoiced)   // GATE-09 phần hoá đơn MOD-09 (F-09-06 R-09-06-45, #35)
            return StopWith(invoiced);

        var fee = r.FeeAmount!.Value;
        var amounts = FolioMath.Compute(fee, 1, 0, 0, service.TaxRate, service.ServiceCharge, service.IsNET);
        var row = NewRevenue(ctx, service, FolioRules.BindingCancelFee, room, r.FolioReservationRoomId, page, fee, 1, 0, 0, amounts,
            $"Phí huỷ phòng {ctx.Reservation.BookingReference}", date, (byte)service.BillType);
        await InsertAsync(row, null, ct);
        await LogAsync("Transaction", row.Id, "ChargeCancelFee",
            [$"{ctx.Names.FolioTitle(r.FolioReservationRoomId)}, trang {page}", $"Phòng: {ctx.Names.Label(room.Id)} {PmsText.RoomMark(room.Id)}", $"Thành tiền: {FolioRules.FormatMoney(row.Total)}"]);

        var bills = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
        return await FinishAsync(requestId, [row], BillBalance(bills, r.FolioReservationRoomId, page), date, [], ct);
    }
}
