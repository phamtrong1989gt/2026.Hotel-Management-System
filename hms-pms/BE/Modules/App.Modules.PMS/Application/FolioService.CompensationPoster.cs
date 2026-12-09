using System.Data;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Điểm nối hẹp <see cref="IFolioCompensationPoster"/> (A-116 DEV CHỐT 2): ghi đền bù từ khiếu nại trong TX-05 của Folio, chạy TRONG giao dịch của MOD-13.</summary>
public partial class FolioService : IFolioCompensationPoster
{
    private const string CodeReservationEnded = "RESERVATION_ENDED";
    private const string MsgReservationEnded = "Đơn không còn phòng đang giữ chỗ hoặc đang ở, không ghi được đền bù; hoàn tiền sau Check-out ghi bằng điều chỉnh ở chức năng giao dịch rồi gắn vào khiếu nại";

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-13-02-5…16 (cùng R-08-02-36…41 trừ CF-29 — R-13-02-29): kiểm hình dạng (ngày mong đợi, số tiền dương nguyên đồng ≤ trần giá, lý do 1–500) → TX-05 {khoá chia sẻ <c>TimeSystem</c> → so ngày (ERR-DAY) → khoá ĐỘC QUYỀN <c>Reservation</c>
    /// → dịch vụ gán <c>COMPENSATION</c> đang Sử dụng, bill thường → đơn còn phòng-đơn Giữ chỗ / Đang ở (không ⇒ trạng thái đổi) → phòng liên quan thuộc đơn → Folio / trang → trần số dư DƯƠNG của bill đọc DƯỚI khoá → INSERT → nhật ký <c>PostService</c>}.
    /// [Side-effect] INSERT <c>Transaction</c> + <c>adm.Log</c> trong giao dịch của người gọi (KHÔNG <c>CommandRequest</c>, KHÔNG commit riêng).
    /// </remarks>
    public async Task<FolioCompensationOutcome> PostCompensationInTransactionAsync(FolioCompensationRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.ExpectedDate == default)
            return Blocked(FolioRules.CodeErrInput, FolioRules.MsgErrInput);
        if (request.Amount <= 0)
            return Blocked("AMOUNT_INVALID", FolioRules.MsgCompensationAmount, nameof(request.Amount));
        if (!FolioRules.IsWhole(request.Amount))
            return Blocked("AMOUNT_NOT_WHOLE", FolioRules.MsgCompensationWhole, nameof(request.Amount));
        if (request.Amount > FolioRules.MaxPrice)
            return Blocked("AMOUNT_INVALID", FolioRules.MsgPriceLimit, nameof(request.Amount));
        if (CheckReason(request.Reason, FolioRules.MsgCompensationReason, FolioRules.MsgCompensationReasonLong) is { } reasonError)
            return Blocked("REASON_REQUIRED", reasonError, nameof(request.Reason));

        var timeout = await LockTimeoutAsync(ct);
        return await _transaction.ExecuteInTransactionAsync(() => RunCompensationForComplaintAsync(request, timeout, ct), IsolationLevel.ReadCommitted, ct);
    }

    private async Task<FolioCompensationOutcome> RunCompensationForComplaintAsync(FolioCompensationRequest r, TimeSpan timeout, CancellationToken ct)
    {
        var (context, date, stop) = await BeginAsync<FolioPostResultDTO>(r.ReservationId, r.ExpectedDate, exclusive: true, timeout, ct);
        if (stop is not null)
            return FromResponse(stop);
        var ctx = context!;

        await _reservationRooms.RequireSameHotelAsync(r.UseReservationRoomId, ct);
        if (r.FolioReservationRoomId is { } folio)
            await _reservationRooms.RequireSameHotelAsync(folio, ct);

        var binding = await _bindings.FirstOrDefaultAsync(x => x.BindingCode == FolioRules.BindingCompensation, cancellationToken: ct);
        var service = binding is null ? null : await _services.FirstOrDefaultAsync(x => x.Id == binding.ServiceId, cancellationToken: ct);
        if (service is null || !service.Status || service.BillType != EBillType.Default)
            return Blocked(FolioRules.CodeBindingMissing, "Khách sạn chưa cấu hình dịch vụ đền bù");

        if (!ctx.Rooms.Any(x => FolioRules.IsOpenGroup(x.Status)))
            return new FolioCompensationOutcome { Code = CodeReservationEnded, Message = MsgReservationEnded, IsStateChange = true };   // R-13-02-5: phòng cuối vừa Check-out
        if (CheckUseRoom(ctx, r.UseReservationRoomId, anyStatus: true) is { } roomBlocked)
            return Blocked(roomBlocked.Code, roomBlocked.Message);
        var (maxPage, _) = await LimitsAsync(ct);
        if (CheckTarget(ctx, r.FolioReservationRoomId, r.Page, maxPage) is { } targetBlocked)
            return Blocked(targetBlocked.Code, targetBlocked.Message);
        if (await InvoiceLockedTargetAsync(ctx.Reservation.Id, r.FolioReservationRoomId, r.Page, ct) is { } invoiced)   // GATE-09 phần hoá đơn MOD-09 (F-09-06 R-09-06-45, #35)
            return Blocked(invoiced.Code, invoiced.Message);

        var amounts = FolioMath.Compute(r.Amount, -1, 0, 0, service.TaxRate, service.ServiceCharge, service.IsNET);
        if (Math.Abs(amounts.Total) > FolioRules.MaxTotal)
            return Blocked("TOTAL_LIMIT", FolioRules.MsgTotalLimit, nameof(r.Amount));

        // R-13-02-12: trần = số dư DƯƠNG của bill đọc DƯỚI khoá Reservation độc quyền (hai lệnh cùng bill chạy tuần tự).
        var bills = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
        var owed = Math.Max(BillBalance(bills, r.FolioReservationRoomId, r.Page), 0);
        if (Math.Abs(amounts.Total) > owed)
            return Blocked(FolioRules.CodeCompensationCap, $"Đền bù vượt số khách còn nợ {FolioRules.FormatMoney(owed)}; phần vượt xử lý ngoài hệ thống");

        var useRoom = ctx.Rooms.First(x => x.Id == r.UseReservationRoomId);
        var reason = FolioRules.Clean(r.Reason)!;
        var row = NewRevenue(ctx, service, FolioRules.BindingCompensation, useRoom, r.FolioReservationRoomId, r.Page, r.Amount, -1, 0, 0, amounts, reason, date, (byte)EBillType.Default);
        await InsertAsync(row, null, ct);
        await LogAsync("Transaction", row.Id, "PostService",
            [$"Đền bù từ khiếu nại: bill Folio {FolioRules.FolioName(r.FolioReservationRoomId)} trang {r.Page}, số tiền {FolioRules.FormatMoney(r.Amount)}, lý do: {PTCore.Common.ChangeLogText.Quote(reason)}"]);

        return new FolioCompensationOutcome { TransactionId = row.Id, BillBalance = BalanceAfter(bills, r.FolioReservationRoomId, r.Page, row.Total), SystemDate = date };
    }

    private static FolioCompensationOutcome Blocked(string code, string message, string? field = null)
        => new() { Code = code, Message = message, Field = field };

    private static FolioCompensationOutcome FromResponse(APIResponse<FolioPostResultDTO> response)
        => new() { Code = response.Data?.ResultCode is { Length: > 0 } code ? code : FolioRules.CodeErrInput, Message = response.Message, Field = response.Field };
}
