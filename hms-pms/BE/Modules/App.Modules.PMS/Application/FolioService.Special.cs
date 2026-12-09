using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

public partial class FolioService
{
    private const string CodeCompensationByComplaint = "COMPENSATION_BY_COMPLAINT";
    private const string CodeNoOpenRoom = "NO_OPEN_ROOM";

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-08-02-36…41: dịch vụ gán <c>COMPENSATION</c>, <c>Quantity</c> −1, <c>Price</c> = số tiền DƯƠNG nên <c>Total</c> ÂM; kiểm CF-29 TRONG giao dịch (Bật ⇒ ERR-STATE); đơn còn phòng-đơn Giữ chỗ / Đang ở; trần = số dư DƯƠNG hiện tại của bill (<c>COMPENSATION_CAP</c>);
    /// lệnh lấy khoá <c>Reservation</c> ĐỘC QUYỀN ngay từ đầu rồi mới đọc số dư. [Side-effect] INSERT <c>Transaction</c>, <c>adm.Log</c> (hành động <c>PostService</c> + lý do), <c>CommandRequest</c>.
    /// </remarks>
    public Task<APIResponse<FolioPostResultDTO>> PostCompensation(PostFolioCompensationCommand model, CancellationToken ct = default)
        => ExecuteAsync<FolioPostResultDTO>(model.RequestId, () => ValidateCompensation(model), timeout => RunCompensationAsync(model, timeout, ct), ct);

    private static APIResponse<FolioPostResultDTO>? ValidateCompensation(PostFolioCompensationCommand m)
    {
        if (ValidateExpectedDate<FolioPostResultDTO>(m.ExpectedDate) is { } input)
            return input;
        if (m.Amount is not { } amount || amount <= 0)
            return RejectField<FolioPostResultDTO>(nameof(m.Amount), FolioRules.MsgCompensationAmount);
        if (!FolioRules.IsWhole(amount))
            return RejectField<FolioPostResultDTO>(nameof(m.Amount), FolioRules.MsgCompensationWhole);
        if (amount > FolioRules.MaxPrice)
            return RejectField<FolioPostResultDTO>(nameof(m.Amount), FolioRules.MsgPriceLimit);
        if (CheckReason(m.Reason, FolioRules.MsgCompensationReason, FolioRules.MsgCompensationReasonLong) is { } reason)
            return RejectField<FolioPostResultDTO>(nameof(m.Reason), reason);
        return null;
    }

    private async Task<FolioAttempt<FolioPostResultDTO>> RunCompensationAsync(PostFolioCompensationCommand m, TimeSpan timeout, CancellationToken ct)
    {
        var requestId = CommandRequestGuard.Normalize(m.RequestId);
        var (context, date, stop) = await BeginAsync<FolioPostResultDTO>(m.ReservationId!.Value, m.ExpectedDate, exclusive: true, timeout, ct);
        if (stop is not null)
            return FolioAttempt<FolioPostResultDTO>.Done(stop);
        var ctx = context!;

        await _reservationRooms.RequireSameHotelAsync(m.UseReservationRoomId!.Value, ct);
        if (m.FolioReservationRoomId is { } folio)
            await _reservationRooms.RequireSameHotelAsync(folio, ct);

        // R-08-02-40: CF-29 kiểm TRONG giao dịch, TRƯỚC mọi kiểm khác — Bật thì đền bù chỉ ghi qua khiếu nại.
        var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == ctx.Reservation.HotelId, cancellationToken: ct);
        if (hotel?.CompensationRequiresComplaint == true)
            return FolioAttempt<FolioPostResultDTO>.State(CodeCompensationByComplaint, FolioRules.MsgStateFallback);

        var binding = await _bindings.FirstOrDefaultAsync(x => x.BindingCode == FolioRules.BindingCompensation, cancellationToken: ct);
        var service = binding is null ? null : await _services.FirstOrDefaultAsync(x => x.Id == binding.ServiceId, cancellationToken: ct);
        if (service is null || !service.Status || service.BillType != EBillType.Default)
            return Stop(FolioRules.CodeBindingMissing, "Khách sạn chưa cấu hình dịch vụ đền bù");

        if (!ctx.Rooms.Any(x => FolioRules.IsOpenGroup(x.Status)))
            return Stop(CodeNoOpenRoom, "Đơn không còn phòng-đơn Giữ chỗ hoặc Đang ở; hoàn tiền sau Check-out dùng Điều chỉnh sau Check-out");
        if (CheckUseRoom(ctx, m.UseReservationRoomId, anyStatus: true) is { } roomBlocked)
            return StopWith(roomBlocked);
        var (maxPage, _) = await LimitsAsync(ct);
        var page = m.Page!.Value;
        if (CheckTarget(ctx, m.FolioReservationRoomId, page, maxPage) is { } blocked)
            return StopWith(blocked);
        if (await InvoiceLockedTargetAsync(ctx.Reservation.Id, m.FolioReservationRoomId, page, ct) is { } invoiced)   // GATE-09 phần hoá đơn MOD-09 (F-09-06 R-09-06-45, #35)
            return StopWith(invoiced);

        var amount = m.Amount!.Value;
        var amounts = FolioMath.Compute(amount, -1, 0, 0, service.TaxRate, service.ServiceCharge, service.IsNET);
        if (Math.Abs(amounts.Total) > FolioRules.MaxTotal)
            return StopAt(nameof(m.Amount), FolioRules.MsgTotalLimit);

        // Trần: giá trị tuyệt đối Total KHÔNG lớn hơn số dư DƯƠNG hiện tại của bill (đọc DƯỚI khoá Reservation độc quyền) — R-08-02-38.
        var bills = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
        var owed = Math.Max(BillBalance(bills, m.FolioReservationRoomId, page), 0);
        if (Math.Abs(amounts.Total) > owed)
            return Stop(FolioRules.CodeCompensationCap, $"Đền bù vượt số khách còn nợ {FolioRules.FormatMoney(owed)}; phần vượt xử lý ngoài hệ thống");

        var useRoom = ctx.Rooms.First(x => x.Id == m.UseReservationRoomId);
        var reason = FolioRules.Clean(m.Reason)!;
        var row = NewRevenue(ctx, service, FolioRules.BindingCompensation, useRoom, m.FolioReservationRoomId, page, amount, -1, 0, 0, amounts, reason, date, (byte)EBillType.Default);
        await InsertAsync(row, null, ct);
        await LogAsync("Transaction", row.Id, "PostService",
            [$"Đền bù: bill Folio {FolioRules.FolioName(m.FolioReservationRoomId)} trang {page}, số tiền {FolioRules.FormatMoney(amount)}, lý do: {PTCore.Common.ChangeLogText.Quote(reason)}"]);

        return await FinishAsync(requestId, [row], BalanceAfter(bills, m.FolioReservationRoomId, page, row.Total), date, [], ct);
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-08-02-42…48: dịch vụ <c>IsDiscountTrans</c> còn hiệu lực theo NGÀY HỆ THỐNG lúc commit; <c>Quantity</c> −1, <c>Price</c> = số giảm nên cả bốn tiền ÂM; kiểu phần trăm tính lại cơ sở = tổng <c>Total</c> Revenue hiệu lực của bill DƯỚI khoá <c>Reservation</c> ĐỘC QUYỀN;
    /// KHÔNG chặn trần theo số khách còn nợ — chỉ cảnh báo mềm (R-08-02-43e). [Side-effect] INSERT <c>Transaction</c>, <c>adm.Log</c>, <c>CommandRequest</c>.
    /// </remarks>
    public Task<APIResponse<FolioPostResultDTO>> PostDiscount(PostFolioDiscountCommand model, CancellationToken ct = default)
        => ExecuteAsync<FolioPostResultDTO>(model.RequestId, () => ValidateDiscount(model), timeout => RunDiscountAsync(model, timeout, ct), ct);

    private static APIResponse<FolioPostResultDTO>? ValidateDiscount(PostFolioDiscountCommand m)
    {
        if (ValidateExpectedDate<FolioPostResultDTO>(m.ExpectedDate) is { } input)
            return input;
        var percent = m.IsPercent == true;
        if (CheckReason(m.Reason, FolioRules.MsgDiscountReason, $"Lý do giảm giá tối đa {(percent ? 450 : 500)} ký tự", percent ? 450 : FolioRules.ReasonMaxLength) is { } reason)
            return RejectField<FolioPostResultDTO>(nameof(m.Reason), reason);
        if (percent)
        {
            if (m.Percent is not { } p || p <= 0 || p > 100)
                return RejectField<FolioPostResultDTO>(nameof(m.Percent), FolioRules.MsgDiscountPercentRange);
            if (FolioRules.Scale(p) > 3)
                return RejectField<FolioPostResultDTO>(nameof(m.Percent), FolioRules.MsgDiscountPercentScale);
        }
        else
        {
            if (m.Amount is not { } a || a <= 0)
                return RejectField<FolioPostResultDTO>(nameof(m.Amount), FolioRules.MsgAmountZero);
            if (!FolioRules.IsWhole(a))
                return RejectField<FolioPostResultDTO>(nameof(m.Amount), "Số tiền giảm phải là số nguyên đồng");
            if (a > FolioRules.MaxPrice)
                return RejectField<FolioPostResultDTO>(nameof(m.Amount), FolioRules.MsgPriceLimit);
        }

        return null;
    }

    private async Task<FolioAttempt<FolioPostResultDTO>> RunDiscountAsync(PostFolioDiscountCommand m, TimeSpan timeout, CancellationToken ct)
    {
        var requestId = CommandRequestGuard.Normalize(m.RequestId);
        var percent = m.IsPercent == true;
        var (context, date, stop) = await BeginAsync<FolioPostResultDTO>(m.ReservationId!.Value, m.ExpectedDate, exclusive: percent, timeout, ct);
        if (stop is not null)
            return FolioAttempt<FolioPostResultDTO>.Done(stop);
        var ctx = context!;

        await _services.RequireSameHotelAsync(m.ServiceId!.Value, ct);
        if (m.UseReservationRoomId is { } use)
            await _reservationRooms.RequireSameHotelAsync(use, ct);
        if (m.FolioReservationRoomId is { } folio)
            await _reservationRooms.RequireSameHotelAsync(folio, ct);

        var service = await _services.FirstOrDefaultAsync(x => x.Id == m.ServiceId.Value, cancellationToken: ct);
        var type = service is null ? null : await _serviceTypes.FirstOrDefaultAsync(x => x.Id == service.ServiceTypeId, cancellationToken: ct);
        if (service is null || type is null)
            return Stop(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);
        if (!service.IsDiscountTrans || type.Nature != EServiceTypeNature.Revenue || !type.Status)
            return Stop("DISCOUNT_SERVICE_INVALID", FolioRules.MsgDiscountNotService);
        var today = DateOnly.FromDateTime(date);
        if (!service.Status || (service.ValidFrom is { } from && today < from) || (service.ValidTo is { } to && today > to))
            return Stop("DISCOUNT_SERVICE_INVALID", $"Mã giảm giá {service.Name} không còn hiệu lực");
        if (service.BillType != EBillType.Default)
            return Stop("DISCOUNT_SERVICE_INVALID", FolioRules.MsgDiscountNotService);

        if (!ctx.Rooms.Any(x => FolioRules.IsOpenGroup(x.Status)))
            return Stop(CodeNoOpenRoom, "Đơn không còn phòng-đơn Giữ chỗ hoặc Đang ở; giảm sau Check-out dùng Điều chỉnh sau Check-out");
        var (maxPage, _) = await LimitsAsync(ct);
        var page = m.Page!.Value;
        if (CheckTarget(ctx, m.FolioReservationRoomId, page, maxPage) is { } blocked)
            return StopWith(blocked);
        if (await InvoiceLockedTargetAsync(ctx.Reservation.Id, m.FolioReservationRoomId, page, ct) is { } invoiced)   // GATE-09 phần hoá đơn MOD-09 (F-09-06 R-09-06-45, #35)
            return StopWith(invoiced);
        if (type.RequireRoom && m.UseReservationRoomId is null)
            return StopAt(nameof(m.UseReservationRoomId), FolioRules.MsgRoomRequired);
        if (CheckUseRoom(ctx, m.UseReservationRoomId, anyStatus: false) is { } roomBlocked)
            return StopWith(roomBlocked);
        var useRoom = m.UseReservationRoomId is { } useId ? ctx.Rooms.First(x => x.Id == useId) : null;

        var reason = FolioRules.Clean(m.Reason)!;
        decimal amount;
        string note = reason;
        string logLine;
        if (percent)
        {
            if (!service.IsNET)
                return StopAt(nameof(m.Percent), FolioRules.MsgDiscountNotNet);
            // Cơ sở = tổng Total Revenue hiệu lực (không ở trang 100) của bill tại lúc ghi, kể cả khoản giảm âm đã ghi — đọc DƯỚI khoá độc quyền (R-08-02-45).
            var basis = await DiscountBasisAsync(ctx.Reservation.Id, m.FolioReservationRoomId, page, ct);
            if (basis <= 0)
                return StopAt(nameof(m.Percent), FolioRules.MsgDiscountNoBase);
            amount = FolioMath.Round(basis * m.Percent!.Value / 100m);
            if (amount == 0)
                return Stop("AMOUNT_ZERO", FolioRules.MsgAmountZero);
            note = $"Giảm {FolioRules.Num(m.Percent.Value)}% của {FolioRules.FormatMoney(basis)}\n{reason}";
            logLine = $"Giảm giá phần trăm: {FolioRules.Num(m.Percent.Value)}% của cơ sở {FolioRules.FormatMoney(basis)} = {FolioRules.FormatMoney(amount)}, lý do: {PTCore.Common.ChangeLogText.Quote(reason)}";
        }
        else
        {
            amount = m.Amount!.Value;
            logLine = $"Giảm giá số tiền: {FolioRules.FormatMoney(amount)}, lý do: {PTCore.Common.ChangeLogText.Quote(reason)}";
        }

        var amounts = FolioMath.Compute(amount, -1, 0, 0, service.TaxRate, service.ServiceCharge, service.IsNET);
        if (Math.Abs(amounts.Total) > FolioRules.MaxTotal)
            return StopAt(nameof(m.Amount), FolioRules.MsgTotalLimit);

        var bills = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
        var owed = Math.Max(BillBalance(bills, m.FolioReservationRoomId, page), 0);
        var warnings = new List<string>();
        if (Math.Abs(amounts.Total) > owed)
            warnings.Add("Số giảm vượt số khách còn nợ, bill sẽ âm và phải hoàn tiền trước khi Check-out");

        var row = NewRevenue(ctx, service, await BindingCodeOfAsync(service.Id, ct), useRoom, m.FolioReservationRoomId, page, amount, -1, 0, 0, amounts, note, date, (byte)EBillType.Default);
        await InsertAsync(row, null, ct);
        await LogAsync("Transaction", row.Id, "PostService", [$"Bill Folio {FolioRules.FolioName(m.FolioReservationRoomId)} trang {page}", logLine]);

        return await FinishAsync(requestId, [row], BalanceAfter(bills, m.FolioReservationRoomId, page, row.Total), date, warnings, ct);
    }

    /// <summary>Cơ sở của giảm giá phần trăm (R-08-02-45): tổng <c>Total</c> các dòng Revenue (Nature 0) của bill — kể cả khoản giảm âm đã ghi. Dùng CHUNG cho lệnh ghi (đọc dưới khoá) và xem trước (AmountPreview, không khoá).</summary>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="folioRoom">Folio của bill (null = MAIN).</param>
    /// <param name="page">Trang của bill.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Cơ sở giảm.</returns>
    private async Task<decimal> DiscountBasisAsync(int reservationId, int? folioRoom, int page, CancellationToken ct)
    {
        var rows = await _transactions.GetAllAsync(x => x.ReservationId == reservationId && x.FolioReservationRoomId == folioRoom && x.Page == page && x.Nature == 0, ct);
        return rows.Sum(x => x.Total);
    }
}
