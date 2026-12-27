using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// F-08-08 Điều chỉnh sau Check-out / sau đóng ngày — K19 <c>AdjustTransaction</c>, quyền <c>Folio/Adjust</c> (ĐỢT 3, A-136 mục 2). Sổ cái CHỈ GHI THÊM: KHÔNG sửa giao dịch cũ; mọi dòng là giao dịch MỚI ở sổ quỹ chung (<c>FolioReservationRoomId</c> trống),
/// <c>PostMode</c> 1, <c>DateSystem</c> = ngày hệ thống HIỆN TẠI (R-08-08-2). Ba dạng dòng: (a) <c>edit</c> có gốc (R-08-08-5, 6, 9) · (b) <c>add</c> dòng bổ sung (R-08-08-10, 11) · (c) <c>reverse</c> đảo dấu thanh toán của ngày đã đóng (R-08-08-12…14),
/// kèm dòng CÂN (Payment / Receivable / Refund) để MỖI bill bị chạm về ĐÚNG 0 (R-08-08-16) — MỘT giao dịch TX-05, nguyên tử. Receivable gốc đã có phân bổ phiếu thu ⇒ chặn qua <see cref="IPartnerReceiptAllocationCheck"/> (#32).
/// Mặc định SRS của câu hỏi mở (A-136): OQ-M08-001 làm tròn theo <see cref="FolioMath"/>; OQ-M08-010 giới hạn số lượng còn lại + snapshot giá / thuế của gốc + chiết khấu theo tỷ lệ; OQ-M08-032 thuế theo tỷ lệ gốc (hoá đơn chờ #34);
/// OQ-M08-054 KHÔNG chép PaymentRef vào dòng đối ứng; OQ-M08-070 không có lối hoàn tác (ghi lần bù). GATE-09 phần hoá đơn MOD-09 qua IFolioInvoiceLockGate (#35, R-09-06-45). Bỏ qua (chưa có module chủ): EV-05 ngoài điểm nối kho K59.
/// </summary>
public partial class FolioService
{
    private const string AdjustKindEdit = "edit";
    private const string AdjustKindAdd = "add";
    private const string AdjustKindReverse = "reverse";
    private const string AdjustKindBalance = "balance";

    /// <summary>Kế hoạch ghi đã tính: các dòng (kèm dòng sản phẩm), bill bị chạm, lỗi đầu tiên (mã, câu) hoặc cờ ERR-STATE.</summary>
    private sealed class AdjustPlan
    {
        public List<(Transaction Row, List<TransactionItem>? Items, string Kind, int Index)> Rows { get; } = [];
        public (string Code, string Message)? Error { get; set; }
        public bool AlreadyReversed { get; set; }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Xem trước: điều kiện mở (R-08-08-3) + bill mặc định (R-08-08-15) + từng dòng tính bằng hàm thuế phí duy nhất + S theo bill (R-08-08-30) — không ghi, không khoá.
    /// Ghi: RequestId → hình dạng → TX-05 { TimeSystem(S) → ExpectedDate → Reservation(X) → ReservationRoom(S) → Shift(S, khi có dòng tiền mặt) → giao dịch gốc(X, Id tăng dần) → kế hoạch DƯỚI khoá → bill trống trước / về 0 sau → Product (K59) → INSERT → nhật ký → CommandRequest }.
    /// </remarks>
    public Task<APIResponse<FolioAdjustResultDTO>> Adjust(AdjustFolioAfterCloseCommand model, CancellationToken ct = default)
        => model.Preview == true
            ? PreviewAdjustAsync(model, ct)
            : ExecuteAsync<FolioAdjustResultDTO>(model.RequestId, () => ValidateAdjustAfter(model), timeout => RunAdjustAfterAsync(model, timeout, ct), ct);

    private static APIResponse<FolioAdjustResultDTO>? ValidateAdjustAfter(AdjustFolioAfterCloseCommand m)
    {
        if (ValidateExpectedDate<FolioAdjustResultDTO>(m.ExpectedDate) is { } input)
            return input;
        if (CheckReason(m.Reason, FolioRules.MsgAdjustAfterReason, FolioRules.MsgReasonTooLong) is { } reason)
            return RejectField<FolioAdjustResultDTO>(nameof(m.Reason), reason);
        return ValidateAdjustShape(m);
    }

    /// <summary>Hình dạng độc lập giao diện của các dòng (dùng cho cả xem trước): ≥ 1 dòng, không phần tử null, dạng / kiểu hợp lệ, mỗi gốc MỘT dòng (bài học #29), dòng cân dương nguyên đồng.</summary>
    private static APIResponse<FolioAdjustResultDTO>? ValidateAdjustShape(AdjustFolioAfterCloseCommand m)
    {
        var lines = m.Lines ?? [];
        var balances = m.Balances ?? [];
        if (lines.Any(x => x is null) || balances.Any(x => x is null))
            return RejectField<FolioAdjustResultDTO>(nameof(m.Lines), FolioRules.MsgNullLine);
        if (m.Preview == true && lines.Count == 0)
            return null;
        if (lines.Count == 0)
            return RejectField<FolioAdjustResultDTO>(nameof(m.Lines), "Hãy thêm ít nhất một dòng điều chỉnh, dòng bổ sung hoặc đảo dấu");
        var roots = lines.Where(x => x.RootId is not null).Select(x => x.RootId!.Value).ToList();
        if (roots.Distinct().Count() != roots.Count)
            return RejectField<FolioAdjustResultDTO>(nameof(m.Lines), "Mỗi giao dịch gốc chỉ một dòng trong một lần điều chỉnh");
        foreach (var line in lines)
        {
            switch (line.Kind)
            {
                case AdjustKindEdit:
                    if (line.RootId is null)
                        return RejectField<FolioAdjustResultDTO>(nameof(m.Lines), "Dòng điều chỉnh phải chọn giao dịch gốc");
                    switch (line.Mode)
                    {
                        case ModeQuantity when line.Quantity is not { } q || q <= 0 || FolioRules.Scale(q) > 3:
                            return RejectField<FolioAdjustResultDTO>(nameof(line.Quantity), "Số lượng điều chỉnh phải lớn hơn 0, tối đa 3 chữ số thập phân");
                        case ModeAmount when line.Amount is not { } a || a <= 0 || !FolioRules.IsWhole(a):
                            return RejectField<FolioAdjustResultDTO>(nameof(line.Amount), "Số tiền điều chỉnh phải là số nguyên đồng lớn hơn 0");
                        case ModePercent when line.Percent is not { } p || p <= 0 || p > 100 || FolioRules.Scale(p) > 3:
                            return Reject<FolioAdjustResultDTO>(FolioRules.CodePercentInvalid, "Phần trăm điều chỉnh phải lớn hơn 0, không quá 100, tối đa 3 chữ số thập phân");
                        case ModeProducts when line.Products is not { Count: > 0 } || line.Products.Any(x => x is null || x.Quantity < 0 || FolioRules.Scale(x.Quantity) > 3) || line.Products.All(x => x.Quantity == 0):
                            return RejectField<FolioAdjustResultDTO>(nameof(line.Products), "Cần ít nhất một sản phẩm có số lượng trả lớn hơn 0");
                        case ModeQuantity or ModeAmount or ModePercent or ModeProducts:
                            break;
                        default:
                            return RejectField<FolioAdjustResultDTO>(nameof(line.Mode), "Kiểu điều chỉnh không hợp lệ");
                    }

                    break;
                case AdjustKindAdd:
                    if (line.ServiceId is null)
                        return RejectField<FolioAdjustResultDTO>(nameof(line.ServiceId), "Dòng bổ sung phải chọn dịch vụ");
                    if (line.Price is { } price && (price < 0 || price > FolioRules.MaxPrice || !FolioRules.IsWhole(price)))
                        return RejectField<FolioAdjustResultDTO>(nameof(line.Price), "Giá phải là số nguyên đồng từ 0 đến 9.999.999.999.999");
                    if (line.Products is not null && line.Products.Any(x => x is null))
                        return RejectField<FolioAdjustResultDTO>(nameof(line.Products), FolioRules.MsgNullLine);
                    break;
                case AdjustKindReverse:
                    if (line.RootId is null)
                        return RejectField<FolioAdjustResultDTO>(nameof(m.Lines), "Dòng đảo dấu phải chọn giao dịch thanh toán gốc");
                    break;
                default:
                    return RejectField<FolioAdjustResultDTO>(nameof(line.Kind), "Dạng dòng điều chỉnh không hợp lệ");
            }
        }

        foreach (var b in balances)
        {
            if (b.Kind is not (KindPayment or KindRefund or KindReceivable))
                return RejectField<FolioAdjustResultDTO>(nameof(b.Kind), "Dòng cân chỉ là thanh toán, hoàn tiền hoặc công nợ đối tác");
            if (b.ServiceId is null)
                return RejectField<FolioAdjustResultDTO>(nameof(b.ServiceId), "Vui lòng chọn phương thức");
            if (b.Amount is not { } amount || amount <= 0 || !FolioRules.IsWhole(amount) || amount > FolioRules.MaxPrice)
                return RejectField<FolioAdjustResultDTO>(nameof(b.Amount), "Số tiền dòng cân phải là số nguyên đồng lớn hơn 0");
            if (b.PaymentRef is { } pr && pr.Trim().Length > FolioRules.PaymentRefMaxLength)
                return RejectField<FolioAdjustResultDTO>(nameof(b.PaymentRef), FolioRules.MsgPaymentRefTooLong);
        }

        return null;
    }

    private async Task<APIResponse<FolioAdjustResultDTO>> PreviewAdjustAsync(AdjustFolioAfterCloseCommand m, CancellationToken ct)
    {
        try
        {
            if (ValidateAdjustShape(m) is { } bad)
                return bad;
            await _reservations.RequireSameHotelAsync(m.ReservationId!.Value, ct);
            var ctx = await LoadContextAsync(m.ReservationId.Value, ct);
            var systemDate = (await _timeSystem.GetAsync(ct))?.Date.Date;
            if (ctx is null || systemDate is not { } date)
                return APIResponseWith<FolioAdjustResultDTO>.WithMessage(false, ctx is null ? FolioRules.MsgNotFound : FolioRules.MsgNoSystemDate);

            var bills = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
            var result = await AdjustHeaderAsync(ctx, bills, date, ct);
            if (!result.Eligible || (m.Lines?.Count ?? 0) == 0)
                return APIResponseWith<FolioAdjustResultDTO>.StatusOk(result);

            var (maxPage, maxQuantity) = await LimitsAsync(ct);
            var plan = await BuildAdjustPlanAsync(ctx, m, date, m.Page ?? result.DefaultPage ?? 1, maxPage, maxQuantity, shiftId: null, preview: true, ct);
            if (plan.AlreadyReversed)
                return Reject<FolioAdjustResultDTO>(CommandRequestGuard.CodeErrState, FolioRules.MsgAlreadyReversed);
            if (plan.Error is { } error)
                return Reject<FolioAdjustResultDTO>(error.Code, error.Message);
            FillAdjustResult(result, plan, bills, ctx);
            return APIResponseWith<FolioAdjustResultDTO>.StatusOk(result);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            return Reject<FolioAdjustResultDTO>(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<FolioAdjustResultDTO>(ex); }
    }

    private async Task<FolioAttempt<FolioAdjustResultDTO>> RunAdjustAfterAsync(AdjustFolioAfterCloseCommand m, TimeSpan timeout, CancellationToken ct)
    {
        var requestId = CommandRequestGuard.Normalize(m.RequestId);
        // Bill bị chạm phải về 0 ⇒ đọc số dư NHIỀU dòng của bill rồi ghi: khoá Reservation ĐỘC QUYỀN ngay từ đầu (bài học #26, cùng lý do decisions #30).
        var (context, date, stop) = await BeginAsync<FolioAdjustResultDTO>(m.ReservationId!.Value, m.ExpectedDate, timeout, ct);
        if (stop is not null)
            return FolioAttempt<FolioAdjustResultDTO>.Done(stop);
        var ctx = context!;

        var bills = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
        var header = await AdjustHeaderAsync(ctx, bills, date, ct);
        if (!header.Eligible)
            return AdjustStop(FolioRules.CodeNotEligible, header.NotEligibleMessage ?? FolioRules.MsgAdjustNotEligible);
        var lineCount = (m.Lines?.Count ?? 0) + (m.Balances?.Count ?? 0);
        if (lineCount > header.MaxLines)
            return AdjustStop(FolioRules.CodeErrLimit, FolioRules.MsgAdjustLimit(header.MaxLines));   // R-08-08-23: tính cả dòng cân

        // ── Ca (R-08-08-18): biết TRƯỚC khoá giao dịch gốc dòng nào cần tiền mặt (đọc không khoá chỉ để CHỌN khoá; tính lại dưới khoá) ──
        var rootIds = (m.Lines ?? []).Where(x => x.RootId is not null).Select(x => x.RootId!.Value).Distinct().Order().ToList();
        foreach (var id in rootIds)
            await _transactions.RequireSameHotelAsync(id, ct);
        var preview = await _transactions.GetAllAsync(x => rootIds.Contains(x.Id), ct);
        var cashServices = new HashSet<int>();
        foreach (var serviceId in (m.Balances ?? []).Select(x => x.ServiceId!.Value).Distinct())
        {
            await _services.RequireSameHotelAsync(serviceId, ct);
            if (await _services.FirstOrDefaultAsync(x => x.Id == serviceId, cancellationToken: ct) is { IsCash: true })
                cashServices.Add(serviceId);
        }

        var needCash = preview.Any(x => x.Nature == 1 && x.IsCash && (m.Lines ?? []).Any(l => l.Kind == AdjustKindReverse && l.RootId == x.Id))
                       || (m.Balances ?? []).Any(b => b.Kind != KindReceivable && cashServices.Contains(b.ServiceId!.Value));
        var needShift = needCash || (m.Lines ?? []).Any(x => x.Kind == AdjustKindReverse) || (m.Balances?.Count ?? 0) > 0;
        var shift = needShift ? await ResolveShiftAsync(needCash, timeout, ct) : (ShiftId: (int?)null, Error: ((string Code, string Message)?)null, StateChanged: false);
        if (shift.StateChanged)
            return FolioAttempt<FolioAdjustResultDTO>.State(FolioRules.ReasonStateChanged, FolioRules.MsgStateFallback);
        if (shift.Error is { } shiftError)
            return AdjustStop(shiftError.Code, shiftError.Message);

        await _rowLock.LockTransactionsAsync(rootIds, timeout, ct);   // độc quyền theo Id tăng dần, SAU Shift (R-08-08-27)

        var (maxPage, maxQuantity) = await LimitsAsync(ct);
        var plan = await BuildAdjustPlanAsync(ctx, m, date, m.Page ?? header.DefaultPage ?? 1, maxPage, maxQuantity, shift.ShiftId, preview: false, ct);
        if (plan.AlreadyReversed)
            return FolioAttempt<FolioAdjustResultDTO>.State("FOLIO_ALREADY_REVERSED", FolioRules.MsgAlreadyReversed);   // R-08-08-13: lưu theo RequestId
        if (plan.Error is { } error)
            return AdjustStop(error.Code, error.Message);
        if (plan.Rows.Count > header.MaxLines)
            return AdjustStop(FolioRules.CodeErrLimit, FolioRules.MsgAdjustLimit(header.MaxLines));

        foreach (var bill in plan.Rows.Select(x => (x.Row.FolioReservationRoomId, x.Row.Page)).Distinct())
        {
            if (await InvoiceLockedTargetAsync(ctx.Reservation.Id, bill.FolioReservationRoomId, bill.Page, ct) is { } invoiced)   // GATE-09 phần hoá đơn MOD-09 (R-09-06-45, chế độ Adjustment; #35)
                return AdjustStop(invoiced.Code, invoiced.Message);
        }

        var reason = FolioRules.Clean(m.Reason)!;
        await LockStockProductsAsync([], plan.Rows.Where(x => x.Items is not null).SelectMany(x => x.Items!).Select(x => x.ProductId), timeout, ct);   // K59 (A-125): SAU khoá Transaction, TRƯỚC lần ghi đầu
        foreach (var (row, items, kind, _) in plan.Rows)
        {
            await InsertAsync(row, items, ct);
            await LogAsync("Transaction", row.Id, "AdjustTransaction",
                [$"Điều chỉnh sau Check-out ({kind switch { AdjustKindEdit => "sửa", AdjustKindAdd => "thêm", AdjustKindReverse => "đảo", _ => "cân" }}): bill sổ quỹ chung trang {row.Page}, thành tiền {FolioRules.FormatMoney(row.Total)}" + (row.ReferentId is { } rid ? $", giao dịch gốc {rid}" : string.Empty) + (row.HasRealCash ? string.Empty : ", không có tiền thật"),
                    $"Lý do: {ChangeLogText.Quote(reason)}"]);
        }

        await LogAsync("Reservation", ctx.Reservation.Id, "AdjustTransaction", [$"Điều chỉnh sau Check-out: {plan.Rows.Count} dòng mới, lý do: {ChangeLogText.Quote(reason)}"]);
        var result = new FolioAdjustResultDTO
        {
            ResultCode = CommandRequestGuard.CodeOk, Eligible = true, SystemDate = date, DefaultPage = header.DefaultPage, MaxLines = header.MaxLines, CanUseReceivable = header.CanUseReceivable,
            TransactionIds = plan.Rows.Select(x => x.Row.Id).ToList(),
        };
        FillAdjustResult(result, plan, bills, ctx);
        var slim = new FolioAdjustResultDTO { ResultCode = CommandRequestGuard.CodeOk, Eligible = true, SystemDate = date, TransactionIds = result.TransactionIds };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(slim), ct);
        return FolioAttempt<FolioAdjustResultDTO>.Done(APIResponseWith<FolioAdjustResultDTO>.StatusOk(result));
    }

    private static FolioAttempt<FolioAdjustResultDTO> AdjustStop(string code, string message)
        => FolioAttempt<FolioAdjustResultDTO>.Done(Reject<FolioAdjustResultDTO>(code, message));

    /// <summary>Điều kiện mở (R-08-08-3), bill mặc định (R-08-08-15), Balance đơn, Receivable dùng được, CF-10.</summary>
    private async Task<FolioAdjustResultDTO> AdjustHeaderAsync(FolioContext ctx, IReadOnlyList<FolioBillTotal> bills, DateTime date, CancellationToken ct)
    {
        var reservationId = ctx.Reservation.Id;
        var anyFinal = ctx.Rooms.Any(x => FolioRules.IsFinalGroup(x.Status));
        var paidBefore = await _transactions.AnyAsync(x => x.ReservationId == reservationId && x.Nature == 1 && x.Page != FolioRules.CancelledPage && x.DateSystem < date.Date, ct);
        var result = new FolioAdjustResultDTO { SystemDate = date, OrderBalance = bills.Where(x => x.Page != FolioRules.CancelledPage).Sum(x => x.Total), MaxLines = await BatchSizeAsync(ct) };
        result.Eligible = anyFinal || paidBefore;
        if (!result.Eligible)
        {
            var oldSpecial = await _transactions.AnyAsync(x => x.ReservationId == reservationId && x.Page != FolioRules.CancelledPage && x.DateSystem < date.Date
                && (x.IsDiscountTrans || x.BindingCode == FolioRules.BindingCompensation), ct);
            result.NotEligibleMessage = FolioRules.MsgAdjustNotEligible + (oldSpecial ? ". " + FolioRules.MsgAdjustNotEligibleDiscount : string.Empty);
            return result;
        }

        var partner = await _partners.FirstOrDefaultAsync(x => x.Id == ctx.Reservation.PartnerId, cancellationToken: ct);
        result.CanUseReceivable = partner is { IsDefault: false };
        var (maxPage, _) = await LimitsAsync(ct);
        var depositPages = (await _transactions.SearchAsync(predicate: x => x.ReservationId == reservationId && x.FolioReservationRoomId == null && x.PaymentKind == KindDeposit && x.Page != FolioRules.CancelledPage,
            select: x => x.Page, cancellationToken: ct)).ToHashSet();
        for (var page = 1; page <= maxPage; page++)
        {
            if (!depositPages.Contains(page) && BillBalance(bills, null, page) == 0)
            {
                result.DefaultPage = page;
                break;
            }
        }

        return result;
    }

    /// <summary>
    /// Hàm làm gì: dựng MỌI dòng của lần điều chỉnh (chưa ghi) và kiểm bill: trang hợp lệ → từng dòng theo dạng → dòng cân (dịch vụ đúng loại, mã tham chiếu, đối tác Receivable, ca tiền mặt) → bill bị chạm trống trước (R-08-08-15) và bằng 0 sau (R-08-08-16).
    /// Gọi DƯỚI khoá khi ghi; không khoá khi xem trước (<paramref name="preview"/>: không đòi ca). Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task<AdjustPlan> BuildAdjustPlanAsync(FolioContext ctx, AdjustFolioAfterCloseCommand m, DateTime date, int defaultPage, int maxPage, decimal maxQuantity, int? shiftId, bool preview, CancellationToken ct)
    {
        var plan = new AdjustPlan();
        var reason = FolioRules.Clean(m.Reason) ?? string.Empty;
        var lines = m.Lines ?? [];
        var rootIds = lines.Where(x => x.RootId is not null).Select(x => x.RootId!.Value).Distinct().ToList();
        foreach (var id in rootIds)
            await _transactions.RequireSameHotelAsync(id, ct);
        var roots = (await _transactions.GetAllAsync(x => rootIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var bills = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
        var adjustments = rootIds.Count == 0 ? [] : await _transactions.GetAllAsync(x => x.ReferentId != null && rootIds.Contains(x.ReferentId.Value) && x.ReferentType == ReferentEdit && x.Page != FolioRules.CancelledPage, ct);
        var shiftIds = roots.Values.Where(x => x.IsCash && x.ShiftId != null).Select(x => x.ShiftId!.Value).Distinct().ToList();
        var sourceShifts = shiftIds.Count == 0 ? [] : (await _shifts.GetAllAsync(x => shiftIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var receivables = roots.Values.Where(x => x.Nature == 1 && x.PaymentKind == KindReceivable && lines.Any(l => l.Kind == AdjustKindReverse && l.RootId == x.Id)).Select(x => x.Id).ToList();
        var allocated = _allocationCheck is not null && receivables.Count > 0 ? await _allocationCheck.GetAllocatedAsync(receivables, ct) : new HashSet<int>();

        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var page = line.Page ?? defaultPage;
            if (page < 1 || page > maxPage || page == FolioRules.CancelledPage)
                return Fail(plan, FolioRules.CodePageInvalid, FolioRules.MsgPageInvalid);

            if (line.Kind == AdjustKindAdd)
            {
                var built = await BuildAddLineAsync(ctx, line, page, reason, date, maxQuantity, ct);
                if (built.Error is { } addError)
                    return Fail(plan, addError.Code, addError.Message);
                plan.Rows.Add((built.Row!, built.Items, AdjustKindAdd, i));
                continue;
            }

            if (!roots.TryGetValue(line.RootId!.Value, out var root) || root.ReservationId != ctx.Reservation.Id)
                return Fail(plan, FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);

            if (line.Kind == AdjustKindReverse)
            {
                if (root.Nature != 1)
                    return Fail(plan, FolioRules.CodeRootNotAllowed, FolioRules.MsgRootNotAllowed("chỉ giao dịch thanh toán mới đảo dấu được"));
                if (root.Page == FolioRules.CancelledPage || root.ReferentType is { } rt && rt != ReferentReplace)
                    return Fail(plan, FolioRules.CodeRootNotAllowed, FolioRules.MsgRootNotAllowed("không còn hiệu lực"));
                if (root.DateSystem.Date >= date.Date)
                    return Fail(plan, FolioRules.CodeRootNotAllowed, FolioRules.MsgRootNotAllowed("thanh toán của ngày hệ thống hiện tại, hãy dùng Huỷ giao dịch"));
                if (await _transactions.AnyAsync(x => x.ReferentId == root.Id && x.ReferentType == ReferentEdit && x.Page != FolioRules.CancelledPage, ct))
                {
                    plan.AlreadyReversed = true;   // R-08-08-13 (đọc DƯỚI khoá độc quyền gốc khi ghi)
                    return plan;
                }

                if (allocated.Contains(root.Id))
                    return Fail(plan, PartnerReceiptRules.CodeReceivableAllocated, PartnerReceiptRules.MsgReceivableAllocated);
                var closedShift = root.IsCash && root.ShiftId is { } sid && sourceShifts.TryGetValue(sid, out var source) && source.Status is EShiftStatus.Closed or EShiftStatus.PendingClose;
                var realCash = line.HasRealCash ?? true;
                if (!realCash && !closedShift)
                    return Fail(plan, FolioRules.CodeCashFlagInvalid, FolioRules.MsgAllocatedHasRealCash);   // R-08-08-14
                if (root.IsCash && shiftId is null && !preview)
                    return Fail(plan, FolioRules.CodeNoOpenShift, FolioRules.MsgNoOpenShift);
                plan.Rows.Add((NewCounter(root, page, reason, date, root.IsCash || shiftId is not null ? shiftId : null, realCash), null, AdjustKindReverse, i));
                continue;
            }

            // ── (a) edit ──
            if (EditRootReason(ctx, root, bills, date) is { } why)
                return Fail(plan, FolioRules.CodeRootNotAllowed, FolioRules.MsgRootNotAllowed(why));
            var remain = RemainOf(root, adjustments.Where(x => x.ReferentId == root.Id).ToList());
            var edit = await BuildEditLineAsync(root, remain, line, reason, date, ct);
            if (edit.Error is { } editError)
                return Fail(plan, editError.Code, editError.Message);
            var row = edit.Row!;
            row.FolioReservationRoomId = null;   // R-08-08-2: sổ quỹ chung
            row.Page = page;
            row.PostMode = FolioRules.PostModeAdjustment;
            row.ChargedToTime = root.BindingCode is FolioRules.BindingRoomHour or FolioRules.BindingLateOut ? root.ChargedToTime : null;   // R-08-08-5
            plan.Rows.Add((row, edit.Items, AdjustKindEdit, i));
        }

        // ── Dòng cân (R-08-08-16…18) ──
        // Dòng cân mang phòng của dòng được điều chỉnh / đảo (Reservation decisions #147, #148: tiền tính theo phòng ĐÍNH); nhiều phòng ⇒ tách theo phòng.
        var shares = plan.Rows.GroupBy(x => x.Row.Page).ToDictionary(g => g.Key, g => RoomShares(g.Select(x => x.Row).ToList()));
        var balances = m.Balances ?? [];
        Partner? partner = null;
        for (var j = 0; j < balances.Count; j++)
        {
            var b = balances[j];
            var page = b.Page ?? defaultPage;
            if (page < 1 || page > maxPage || page == FolioRules.CancelledPage)
                return Fail(plan, FolioRules.CodePageInvalid, FolioRules.MsgPageInvalid);
            var kind = b.Kind!.Value;
            var (service, serviceError) = await LoadPaymentServiceAsync(b.ServiceId, kind, nameof(b.ServiceId), ct);
            if (serviceError is not null)
                return Fail(plan, serviceError.Response?.Data?.ResultCode ?? FolioRules.CodeBindingMissing, serviceError.Response?.Message ?? FolioRules.MsgNoPaymentService(kind));
            var paymentRef = FolioRules.Clean(b.PaymentRef);
            if (service!.RequirePaymentRef && paymentRef is null)
                return Fail(plan, FolioRules.CodePaymentRefRequired, $"{FolioRules.MsgPaymentRefRequired} (dòng cân {j + 1})");
            if (kind == KindReceivable)
            {
                partner ??= await _partners.FirstOrDefaultAsync(x => x.Id == ctx.Reservation.PartnerId, cancellationToken: ct);
                if (partner is null)
                    return Fail(plan, "PARTNER_HOTEL_MISMATCH", FolioRules.MsgPartnerHotel);
                if (partner.IsDefault)
                    return Fail(plan, "PARTNER_DEFAULT", FolioRules.MsgPartnerDefault);
            }

            var cash = service.IsCash && kind != KindReceivable;
            if (cash && shiftId is null && !preview)
                return Fail(plan, FolioRules.CodeNoOpenShift, FolioRules.MsgNoOpenShift);
            var left = b.Amount!.Value;
            while (left > 0)
            {
                var share = shares.GetValueOrDefault(page)?.FirstOrDefault(x => x.Remain > 0);
                var part = share is null ? left : Math.Min(left, share.Remain);
                var row = NewPaymentRow(ctx, service, kind, cash, null, page, kind == KindRefund ? part : -part, paymentRef, reason, date, shiftId);
                row.PostMode = FolioRules.PostModeAdjustment;
                row.UseReservationRoomId = share?.UseRoom;
                row.RoomId = share?.RoomId;
                plan.Rows.Add((row, null, AdjustKindBalance, lines.Count + j));
                if (share is not null)
                    share.Remain -= part;
                left -= part;
            }
        }

        if (plan.Rows.Any(x => Math.Abs(x.Row.Total) > FolioRules.MaxTotal))
            return Fail(plan, "TOTAL_LIMIT", FolioRules.MsgTotalLimit);

        var effective = await CompensationRowsAsync(ctx.Reservation.Id, ct);
        if (FolioRules.FindCompensationOver(effective, effective.Concat(plan.Rows.Select((x, i) => CompensationRow(x.Row, -1 - i))).ToList()) is { } over)
            return Fail(plan, FolioRules.CodeCompensationOver, FolioRules.MsgCompensationOver(over.Service, over.Compensation));   // R-08-02-38 (xem trước và ghi)

        // ── Bill bị chạm: trống trước (R-08-08-15) và về ĐÚNG 0 sau, gồm cả giao dịch có từ trước lệnh (R-08-08-16); dấu dòng cân đúng chiều S ──
        var refundTotal = 0m;   // tổng dòng cân HOÀN TIỀN người dùng gõ (bill khách thừa ⇒ mọi dòng cân của bill là Refund — kiểm ngay dưới)
        var refundNeed = 0m;    // phần hoàn CẦN để các bill bị chạm có S < 0 về 0 = Σ |S| (bill bị chạm luôn trống trước nên |S| chính là số hoàn đưa trang về 0)
        foreach (var page in plan.Rows.Select(x => x.Row.Page).Distinct().Order())
        {
            var before = BillBalance(bills, null, page);
            if (before != 0)
                return Fail(plan, FolioRules.CodeBillNotEmpty, FolioRules.MsgBillNotEmpty(page, before));
            var sum = plan.Rows.Where(x => x.Row.Page == page && x.Kind != AdjustKindBalance).Sum(x => x.Row.Total);
            var balancing = plan.Rows.Where(x => x.Row.Page == page && x.Kind == AdjustKindBalance).ToList();
            if (sum < 0)
            {
                refundTotal += balancing.Sum(x => x.Row.Total);
                refundNeed += 0m - sum;
            }

            if (sum == 0 && balancing.Count > 0)
                return Fail(plan, FolioRules.CodeBillNotZero, $"Bill (sổ quỹ chung, trang {page}) không chênh lệch: không được thêm dòng cân");   // S = 0 ⇒ không thu / hoàn khống
            if (sum > 0 && balancing.Any(x => x.Row.PaymentKind == KindRefund))
                return Fail(plan, FolioRules.CodeBillNotZero, $"Bill (sổ quỹ chung, trang {page}) khách nợ thêm: dòng cân phải là thanh toán hoặc công nợ đối tác");
            if (sum < 0 && balancing.Any(x => x.Row.PaymentKind != KindRefund))
                return Fail(plan, FolioRules.CodeBillNotZero, $"Bill (sổ quỹ chung, trang {page}) khách thừa: dòng cân phải là hoàn tiền");
            if (!preview && before + sum + balancing.Sum(x => x.Row.Total) != 0)
                return Fail(plan, FolioRules.CodeBillNotZero, FolioRules.MsgBillNotZero(page));
        }

        // ── Trần hoàn theo CẢ ĐƠN (A-232, R-08-08-16 «Làm rõ A-232»): trần CHỈ là TIỀN THẬT đã thu ròng của đơn = mọi dòng đơn (trừ trang huỷ 100) CỘNG các dòng không-phải-dòng-cân của chính lệnh (dòng đảo dấu thanh toán làm giảm tiền thật);
        // KHÔNG min với số thừa của đơn (đơn còn bill khác nợ, hay lệnh thu ở trang này hoàn ở trang khác, đều không hạ trần). Số đem so là phần hoàn CẦN (Σ |S| các trang có S < 0), không phải số dòng cân gõ: dòng cân gõ dư là lỗi «bill khác 0»
        // (BILL_NOT_ZERO khi ghi; xem trước vẫn trả kết quả như trước A-232), không phải REFUND_CAP. Phạm vi ĐƠN vì dòng điều chỉnh / dòng cân ghi vào sổ quỹ chung (R-08-08-2) còn tiền khách đã trả thường nằm ở bill phòng.
        // Kiểm cả khi xem trước, cùng MỘT cửa kiểm với lệnh Hoàn tiền và PAY_ALL_BILLS: đưa Balance = −refundNeed để trần của cửa = min(refundNeed, tiền thật) ⇒ chặn khi và chỉ khi min(dòng cân, cần) > tiền thật; [M] = tiền thật (không âm). ──
        var refundAsked = Math.Min(refundTotal, refundNeed);
        if (refundAsked > 0)
        {
            var orderMoney = FolioRules.OrderMoney(bills) + FolioRules.MoneyOf(plan.Rows.Where(x => x.Kind != AdjustKindBalance).Select(x => (x.Row.Nature, x.Row.PaymentKind, x.Row.Total)));
            if (EnsureRefundAllowed(orderMoney with { Balance = 0m - refundNeed }, refundAsked, wholeOrder: true) is { } refundBlocked)
                return Fail(plan, refundBlocked.Code, refundBlocked.Message);
        }

        return plan;
    }

    private static AdjustPlan Fail(AdjustPlan plan, string code, string message)
    {
        plan.Error = (code, message);
        return plan;
    }

    /// <summary>Lý do gốc KHÔNG điều chỉnh được ở F-08-08 (R-08-08-5, 6); null = hợp lệ.</summary>
    private static string? EditRootReason(FolioContext ctx, Transaction root, IReadOnlyList<FolioBillTotal> bills, DateTime date)
    {
        if (root.Page == FolioRules.CancelledPage)
            return "không còn hiệu lực";
        if (root.Nature != 0)
            return "chỉ đảo dấu được, hãy chọn Đảo dấu thanh toán";
        if (root.PostMode == FolioRules.PostModeAdjustment || root.ReferentType == ReferentEdit)
            return "đã là một lần điều chỉnh, sai thì ghi lần điều chỉnh bù";
        if (root.ReferentType is { } rt && rt != ReferentReplace)
            return "không còn hiệu lực";
        if (root.IsDiscountTrans || root.BindingCode == FolioRules.BindingCompensation)
            return "không điều chỉnh được, hãy ghi giao dịch bù ở ngày hôm nay";
        if (root.Quantity <= 0)
            return "chỉ giao dịch doanh thu có số lượng dương";
        if (!IsFolioClosed(ctx, root.FolioReservationRoomId, bills) && root.DateSystem.Date >= date.Date)
            return "giao dịch của Folio chưa đóng sổ và mang ngày hệ thống hiện tại, hãy Huỷ giao dịch rồi ghi mới";
        return null;
    }

    /// <summary>Dòng điều chỉnh (dạng a) theo bốn kiểu nhập (R-08-08-5, 9, 23): kế thừa snapshot của gốc; làm hết phần còn lại ⇒ lấy ĐÚNG phần còn lại từng thành phần.</summary>
    private async Task<(Transaction? Row, List<TransactionItem>? Items, (string Code, string Message)? Error)> BuildEditLineAsync(Transaction root, AdjustRemain remain, FolioAdjustLine line, string reason, DateTime date, CancellationToken ct)
    {
        switch (line.Mode)
        {
            case ModeQuantity:
            {
                if (root.BillType != (byte)EBillType.Default)
                    return (null, null, (FolioRules.CodeRootNotAllowed, FolioRules.MsgRootNotAllowed("dịch vụ theo từng sản phẩm, hãy điều chỉnh theo số lượng từng sản phẩm")));
                var q = line.Quantity!.Value;
                if (q > remain.Quantity)
                    return (null, null, (FolioRules.CodeQtyExceeds, FolioRules.MsgQtyExceeds(remain.Quantity)));
                var row = q == remain.Quantity
                    ? NewAdjustment(root, -q, -remain.Discount, -remain.First, -remain.Service, -remain.Tax, reason, date)
                    : NewAdjustment(root, -q, -Math.Min(FolioMath.Share(root.TotalDiscount, q, root.Quantity), remain.Discount),
                        -Math.Min(FolioMath.Share(root.TotalFirstTax, q, root.Quantity), remain.First), -Math.Min(FolioMath.Share(root.TotalService, q, root.Quantity), remain.Service),
                        -Math.Min(FolioMath.Share(root.TotalTax, q, root.Quantity), remain.Tax), reason, date);
                return row.Total == 0 ? (null, null, ("AMOUNT_ZERO", FolioRules.MsgAmountZero)) : (row, null, null);
            }

            case ModeProducts:
            {
                if (root.BillType != (byte)EBillType.BillItems)
                    return (null, null, (FolioRules.CodeRootNotAllowed, FolioRules.MsgRootNotAllowed("dịch vụ thường, hãy điều chỉnh theo số lượng")));
                var adjustmentIds = (await _transactions.GetAllAsync(x => x.ReferentId == root.Id && x.ReferentType == ReferentEdit && x.Page != FolioRules.CancelledPage, ct)).Select(x => x.Id).Append(root.Id).ToList();
                var itemList = await _items.GetAllAsync(x => adjustmentIds.Contains(x.TransactionId), ct);
                var rootItems = itemList.Where(x => x.TransactionId == root.Id).ToList();
                var left = rootItems.GroupBy(x => x.ProductId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity) + itemList.Where(x => x.TransactionId != root.Id && x.ProductId == g.Key).Sum(x => x.Quantity));
                var requested = line.Products!.Where(x => x.Quantity > 0).GroupBy(x => x.ProductId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));   // bài học #29: cộng dồn theo sản phẩm
                var items = new List<TransactionItem>();
                decimal value = 0;
                foreach (var (productId, asked) in requested)
                {
                    var template = rootItems.FirstOrDefault(x => x.ProductId == productId);
                    if (template is null || !left.TryGetValue(productId, out var available) || asked > available)
                        return (null, null, (FolioRules.CodeQtyExceeds, FolioRules.MsgQtyExceeds(template is null ? 0 : left.GetValueOrDefault(productId))));
                    var total = FolioMath.Round(template.Price * asked);
                    value += total;
                    items.Add(new TransactionItem
                    {
                        HotelId = root.HotelId, ProductId = template.ProductId, ProductName = template.ProductName, WarehouseId = template.WarehouseId,
                        Quantity = -asked, Price = template.Price, Total = -total, CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId,
                    });
                }

                var all = left.Where(x => x.Value > 0).All(x => requested.TryGetValue(x.Key, out var asked) && asked == x.Value);
                var row = all
                    ? NewAdjustment(root, -1, -remain.Discount, -remain.First, -remain.Service, -remain.Tax, reason, date)
                    : NewAdjustment(root, -1, -Math.Min(FolioMath.Share(root.TotalDiscount, value, root.Price), remain.Discount),
                        -Math.Min(FolioMath.Share(root.TotalFirstTax, value, root.Price), remain.First), -Math.Min(FolioMath.Share(root.TotalService, value, root.Price), remain.Service),
                        -Math.Min(FolioMath.Share(root.TotalTax, value, root.Price), remain.Tax), reason, date);
                row.Price = value;
                return row.Total == 0 ? (null, null, ("AMOUNT_ZERO", FolioRules.MsgAmountZero)) : (row, items, null);
            }

            default:
            {
                if (root.BillType != (byte)EBillType.Default)
                    return (null, null, (FolioRules.CodeRootNotAllowed, FolioRules.MsgRootNotAllowed("dịch vụ theo từng sản phẩm chỉ điều chỉnh theo số lượng từng sản phẩm")));
                if (remain.Total <= 0)
                    return (null, null, (FolioRules.CodeAmountExceeds, FolioRules.MsgAmountExceeds(0)));
                var d = line.Mode == ModePercent ? FolioMath.Round(remain.Total * line.Percent!.Value / 100m) : line.Amount!.Value;   // R-08-08-9 (3): làm tròn nửa lên về đồng
                if (d > remain.Total)
                    return (null, null, (FolioRules.CodeAmountExceeds, FolioRules.MsgAmountExceeds(remain.Total)));
                if (d <= 0)
                    return (null, null, ("AMOUNT_ZERO", FolioRules.MsgAmountZero));
                if (d == remain.Total)
                    return (NewAdjustment(root, -remain.Quantity, -remain.Discount, -remain.First, -remain.Service, -remain.Tax, reason, date), null, null);
                var qty = Math.Min(Math.Max(Math.Round(remain.Quantity * d / remain.Total, 3, MidpointRounding.AwayFromZero), 0.001m), remain.Quantity);
                // R-08-08-9: TotalFirstTax / TotalService chia theo tỷ lệ PHẦN CÒN LẠI của gốc, TotalTax nhận phần dư (chặn trần từng thành phần còn lại).
                var first = FolioMath.Share(remain.First, d, remain.Total);
                var service = FolioMath.Share(remain.Service, d, remain.Total);
                var split = FolioMath.SplitCapped(d, first, service, d - first - service, remain.First, remain.Service, remain.Tax);
                return (NewAdjustment(root, -qty, -Math.Min(FolioMath.Share(remain.Discount, d, remain.Total), remain.Discount), -split.First, -split.Service, -split.Tax, reason, date), null, null);
            }
        }
    }

    /// <summary>Dòng bổ sung (dạng b; R-08-08-10, 11, 20): dịch vụ doanh thu đang dùng; KHÔNG COMPENSATION / giảm giá / ROOM_HOUR / EAL_*; CHO ROOM_DAY và CANCEL_FEE; giá do kế toán nhập (không áp IsAllowEditPrice); phòng phát sinh là phòng-đơn BẤT KỲ của đơn.</summary>
    private async Task<(Transaction? Row, List<TransactionItem>? Items, (string Code, string Message)? Error)> BuildAddLineAsync(FolioContext ctx, FolioAdjustLine line, int page, string reason, DateTime date, decimal maxQuantity, CancellationToken ct)
    {
        await _services.RequireSameHotelAsync(line.ServiceId!.Value, ct);
        var service = await _services.FirstOrDefaultAsync(x => x.Id == line.ServiceId.Value, cancellationToken: ct);
        var type = service is null ? null : await _serviceTypes.FirstOrDefaultAsync(x => x.Id == service.ServiceTypeId, cancellationToken: ct);
        if (service is null || type is null)
            return (null, null, (FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound));
        if (!service.Status || !type.Status || type.Nature != EServiceTypeNature.Revenue)
            return (null, null, (FolioRules.CodeServiceInactive, "Dịch vụ không dùng được để ghi giao dịch doanh thu"));
        var binding = await BindingCodeOfAsync(service.Id, ct);
        if (service.IsDiscountTrans || binding == FolioRules.BindingCompensation)
            return (null, null, (FolioRules.CodeServiceNotAllowed, "Điều chỉnh sau Check-out không dùng dịch vụ đền bù hoặc giảm giá toàn đơn; hãy ghi giao dịch bù ở ngày hôm nay"));
        if (binding is FolioRules.BindingRoomHour or FolioRules.BindingEarlyIn or FolioRules.BindingLateOut)
            return (null, null, (FolioRules.CodeServiceNotAllowed, "Không có dòng bổ sung tiền phòng theo giờ hoặc phụ phí đến sớm / về muộn"));

        if (type.RequireRoom && line.UseReservationRoomId is null)
            return (null, null, (FolioRules.CodeRoomState, FolioRules.MsgRoomRequired));
        if (CheckUseRoom(ctx, line.UseReservationRoomId, anyStatus: true) is { } roomBlocked)
            return (null, null, roomBlocked);
        var useRoom = line.UseReservationRoomId is { } useId ? ctx.Rooms.First(x => x.Id == useId) : null;

        var price = line.Price ?? service.Price;
        decimal quantity;
        List<TransactionItem>? items = null;
        if (service.BillType == EBillType.BillItems)
        {
            var built = await BuildItemsAsync(service, line.Products, maxQuantity, ct);
            if (built.Error is { } itemError)
                return (null, null, ("PRODUCT_INVALID", itemError));
            items = built.Items;
            price = items!.Sum(x => x.Total);
            quantity = 1;
        }
        else
        {
            quantity = line.Quantity ?? 0;
            if (quantity <= 0 || FolioRules.Scale(quantity) > 3)
                return (null, null, ("QTY_LIMIT", "Số lượng phải lớn hơn 0, tối đa 3 chữ số thập phân"));
            if (quantity > maxQuantity)
                return (null, null, ("QTY_LIMIT", $"Số lượng vượt giới hạn {FolioRules.Num(maxQuantity)}"));
        }

        var amounts = FolioMath.Compute(price, quantity, 0, 0, service.TaxRate, service.ServiceCharge, service.IsNET);
        if (amounts.Total == 0)
            return (null, null, ("AMOUNT_ZERO", FolioRules.MsgAmountZero));   // không ghi dòng 0 đồng
        var row = NewRevenue(ctx, service, binding, useRoom, null, page, price, quantity, 0, 0, amounts, reason, date, (byte)service.BillType);
        row.PostMode = FolioRules.PostModeAdjustment;   // KHÔNG chiếm ô tiền phòng (UX_… lọc PostMode = 0) — R-08-08-11
        return (row, items, null);
    }

    /// <summary>Dòng ĐỐI ỨNG của đảo dấu thanh toán (dạng c; R-08-08-12): cùng dịch vụ, số lượng và mọi thành phần tiền bằng số đối của gốc, <c>ReferentType</c> Edit, sổ quỹ chung, ngày hiện tại, <c>PostMode</c> 1,
    /// <c>PaymentRef</c> TRỐNG (OQ-M08-054), ca = ca mở của người thực hiện; <paramref name="hasRealCash"/> theo R-08-08-14.</summary>
    private Transaction NewCounter(Transaction root, int page, string reason, DateTime date, int? shiftId, bool hasRealCash) => new()
    {
        HotelId = root.HotelId, ReservationId = root.ReservationId, UseReservationRoomId = root.UseReservationRoomId, FolioReservationRoomId = null, RoomId = root.RoomId,
        ServiceId = root.ServiceId, ServiceName = root.ServiceName, BindingCode = root.BindingCode, IsDiscountTrans = false,
        Nature = root.Nature, PaymentKind = root.PaymentKind, IsCash = root.IsCash, BillType = root.BillType, Page = page,
        Price = root.Price, Quantity = -root.Quantity, TaxRate = root.TaxRate, ServiceRate = root.ServiceRate, DiscountRate = 0, DiscountPrice = 0,
        TotalDiscount = -root.TotalDiscount, TotalFirstTax = -root.TotalFirstTax, TotalService = -root.TotalService, TotalTax = -root.TotalTax, Total = -root.Total, IsNET = root.IsNET,
        ReferentId = root.Id, ReferentType = ReferentEdit, DateSystem = date, ShiftId = shiftId, PaymentRef = null, PostMode = FolioRules.PostModeAdjustment, HasRealCash = hasRealCash,
        TaxFormulaVersion = root.TaxFormulaVersion, Note = reason, CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId,
    };

    /// <summary>Phần dòng cân còn phải gán cho một phòng đính (null = không đính).</summary>
    private sealed class RoomShare
    {
        public int? UseRoom { get; init; }
        public int? RoomId { get; init; }
        public decimal Remain { get; set; }
    }

    /// <summary>
    /// Phân phần cân của một trang theo phòng đính của các dòng điều chỉnh / đảo: chỉ phòng có tiền CÙNG chiều với tổng chênh lệch, phòng trước, phần không đính sau.
    /// Trang có phòng tăng lẫn phòng giảm chỉ cân được phần ròng (một lần điều chỉnh không vừa thu vừa hoàn).
    /// </summary>
    private static List<RoomShare> RoomShares(IReadOnlyCollection<Transaction> rows)
    {
        var sign = Math.Sign(rows.Sum(x => x.Total));
        return rows.GroupBy(x => x.UseReservationRoomId)
            .Select(g => (g.Key, g.First().RoomId, Total: g.Sum(x => x.Total)))
            .Where(x => x.Total != 0 && Math.Sign(x.Total) == sign)
            .OrderBy(x => x.Key is null)
            .Select(x => new RoomShare { UseRoom = x.Key, RoomId = x.RoomId, Remain = Math.Abs(x.Total) })
            .ToList();
    }

    private static void FillAdjustResult(FolioAdjustResultDTO result, AdjustPlan plan, IReadOnlyList<FolioBillTotal> bills, FolioContext ctx)
    {
        result.Lines = plan.Rows.Select(x => new FolioAdjustLineDTO
        {
            Kind = x.Kind, Index = x.Index, RootId = x.Row.ReferentId, ServiceId = x.Row.ServiceId, ServiceName = x.Row.ServiceName, Page = x.Row.Page, Quantity = x.Row.Quantity, Price = x.Row.Price,
            TotalFirstTax = x.Row.TotalFirstTax, TotalService = x.Row.TotalService, TotalTax = x.Row.TotalTax, TaxRate = x.Row.TaxRate, ServiceRate = x.Row.ServiceRate, Total = x.Row.Total, TransactionId = x.Row.Id > 0 ? x.Row.Id : null,
        }).ToList();
        result.Bills = plan.Rows.Select(x => x.Row.Page).Distinct().Order().Select(page =>
        {
            var before = BillBalance(bills, null, page);
            var sum = plan.Rows.Where(x => x.Row.Page == page && x.Kind != AdjustKindBalance).Sum(x => x.Row.Total);
            var balancing = plan.Rows.Where(x => x.Row.Page == page && x.Kind == AdjustKindBalance).Sum(x => x.Row.Total);
            return new FolioAdjustBillDTO
            {
                Page = page, BalanceBefore = before, Sum = sum, BalancingTotal = balancing, SuggestedAmount = Math.Abs(sum), BalanceAfter = before + sum + balancing,
                SuggestedKind = sum > 0 ? (result.CanUseReceivable ? KindReceivable : KindPayment) : sum < 0 ? KindRefund : null,
            };
        }).ToList();
        _ = ctx;
    }
}
