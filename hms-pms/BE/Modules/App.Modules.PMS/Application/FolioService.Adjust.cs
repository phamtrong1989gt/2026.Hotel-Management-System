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
    private const byte ReferentCancel = 0;
    private const byte ReferentCreateCancel = 1;
    private const byte ReferentEdit = 2;
    private const byte ReferentReplace = 3;
    private const string ModeQuantity = "quantity";
    private const string ModeProducts = "products";
    private const string ModePercent = "percent";
    private const string ModeAmount = "amount";

    /// <summary>Phần còn lại của một giao dịch gốc sau các dòng điều chỉnh còn hiệu lực đã trỏ về nó (R-08-02-27): số lượng và từng thành phần tiền.</summary>
    private sealed record AdjustRemain(decimal Quantity, decimal Discount, decimal First, decimal Service, decimal Tax, decimal Total);

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-08-02-26…30: chỉ giao dịch Revenue hợp lệ cùng MỘT bill; khoá <c>Reservation</c> chia sẻ (ĐỘC QUYỀN khi đơn đang có đền bù hiệu lực — R-08-04-45), khoá độc quyền giao dịch gốc theo <c>Id</c> tăng dần rồi tính số lượng còn lại DƯỚI khoá; kiểu <c>quantity</c> / <c>products</c> cho MỘT gốc, <c>percent</c> / <c>amount</c> cho một hoặc nhiều gốc <c>BillType</c> 0
    /// (phân bổ phần dư lớn nhất có chặn trần). Dòng điều chỉnh: <c>Quantity</c> ÂM, <c>ReferentId</c> = gốc, <c>ReferentType</c> Edit, <c>DateSystem</c> hôm nay, KHÔNG chiếm ô tiền phòng. Gốc KHÔNG đổi. [Side-effect] INSERT <c>Transaction</c> (+ <c>TransactionItem</c> âm), <c>adm.Log</c>, <c>CommandRequest</c>.
    /// </remarks>
    public Task<APIResponse<FolioPostResultDTO>> AdjustPartial(AdjustFolioPartialCommand model, CancellationToken ct = default)
        => ExecuteAsync<FolioPostResultDTO>(model.RequestId, () => ValidateAdjust(model), timeout => RunAdjustAsync(model, timeout, ct), ct);

    private static APIResponse<FolioPostResultDTO>? ValidateAdjust(AdjustFolioPartialCommand m)
    {
        if (ValidateExpectedDate<FolioPostResultDTO>(m.ExpectedDate) is { } input)
            return input;
        var ids = m.TransactionIds?.Distinct().ToList() ?? [];
        if (ids.Count == 0)
            return RejectField<FolioPostResultDTO>(nameof(m.TransactionIds), FolioRules.MsgCancelNoSelection);
        if (ids.Count > FolioRules.MaxCancelCount)
            return RejectField<FolioPostResultDTO>(nameof(m.TransactionIds), $"Một lệnh điều chỉnh tối đa {FolioRules.MaxCancelCount} giao dịch, bạn đã chọn {ids.Count}");
        if (CheckReason(m.Reason, FolioRules.MsgAdjustReasonRequired, FolioRules.MsgReasonTooLong) is { } reason)
            return RejectField<FolioPostResultDTO>(nameof(m.Reason), reason);

        switch (m.Mode)
        {
            case ModeQuantity:
                if (ids.Count != 1)
                    return RejectField<FolioPostResultDTO>(nameof(m.TransactionIds), "Điều chỉnh theo số lượng chỉ chọn một giao dịch");
                if (m.Quantity is not { } q || q <= 0 || FolioRules.Scale(q) > 3)
                    return RejectField<FolioPostResultDTO>(nameof(m.Quantity), "Số lượng điều chỉnh phải lớn hơn 0, tối đa 3 chữ số thập phân");
                break;
            case ModeProducts:
                if (ids.Count != 1)
                    return RejectField<FolioPostResultDTO>(nameof(m.TransactionIds), "Điều chỉnh theo sản phẩm chỉ chọn một giao dịch");
                if (m.Products is not { Count: > 0 } || m.Products.Any(x => x is null) || m.Products.Any(x => x.Quantity < 0 || FolioRules.Scale(x.Quantity) > 3) || m.Products.All(x => x.Quantity == 0))
                    return RejectField<FolioPostResultDTO>(nameof(m.Products), "Cần ít nhất một sản phẩm có số lượng trả lớn hơn 0");
                break;
            case ModePercent:
                if (m.Percent is not { } p || p <= 0 || p > 100)
                    return RejectField<FolioPostResultDTO>(nameof(m.Percent), "Phần trăm điều chỉnh phải lớn hơn 0 và không quá 100");
                if (FolioRules.Scale(p) > 3)
                    return RejectField<FolioPostResultDTO>(nameof(m.Percent), FolioRules.MsgDiscountPercentScale);
                break;
            case ModeAmount:
                if (m.Amount is not { } a || a <= 0 || !FolioRules.IsWhole(a))
                    return RejectField<FolioPostResultDTO>(nameof(m.Amount), "Số tiền điều chỉnh phải là số nguyên đồng lớn hơn 0");
                break;
            default:
                return RejectField<FolioPostResultDTO>(nameof(m.Mode), "Kiểu điều chỉnh không hợp lệ");
        }

        return null;
    }

    private async Task<FolioAttempt<FolioPostResultDTO>> RunAdjustAsync(AdjustFolioPartialCommand m, TimeSpan timeout, CancellationToken ct)
    {
        var requestId = CommandRequestGuard.Normalize(m.RequestId);
        var ids = m.TransactionIds!.Distinct().Order().ToList();
        // Điều chỉnh một phần luôn GIẢM tiền dịch vụ: đơn đang có đền bù hiệu lực ⇒ khoá Reservation ĐỘC QUYỀN ngay từ đầu (R-08-04-45; hai lệnh giảm dịch vụ đồng thời, mỗi lệnh tự qua kiểm COMPENSATION_OVER, vẫn có thể
        // cộng lại làm đền bù lớn hơn dịch vụ); đơn không có đền bù giữ khoá chia sẻ. Đọc không khoá chỉ để CHỌN kiểu khoá (R-08-04-24).
        var exclusive = await HasActiveCompensationAsync(m.ReservationId!.Value, ct);
        var (context, date, stop) = await BeginAsync<FolioPostResultDTO>(m.ReservationId!.Value, m.ExpectedDate, exclusive, timeout, ct);
        if (stop is not null)
            return FolioAttempt<FolioPostResultDTO>.Done(stop);
        var ctx = context!;

        foreach (var id in ids)
            await _transactions.RequireSameHotelAsync(id, ct);
        await _rowLock.LockTransactionsAsync(ids, timeout, ct);   // độc quyền theo Id tăng dần, DƯỚI Reservation (R-08-02-20)

        var roots = await _transactions.GetAllAsync(x => ids.Contains(x.Id), ct);
        if (roots.Count != ids.Count || roots.Any(x => x.ReservationId != ctx.Reservation.Id))
            return Stop(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);
        if (roots.Select(x => (x.FolioReservationRoomId, x.Page)).Distinct().Count() != 1)
            return Stop("ADJUST_SOURCE_INVALID", "Chỉ điều chỉnh các giao dịch cùng một Folio và một trang");

        foreach (var root in roots)
        {
            if (SourceReason(root) is { } why)
                return Stop("ADJUST_SOURCE_INVALID", $"Giao dịch này không điều chỉnh một phần được: {why}");
        }

        var first = roots[0];
        var (maxPage, _) = await LimitsAsync(ct);
        if (CheckTarget(ctx, first.FolioReservationRoomId, first.Page, maxPage) is { } blocked)
            return StopWith(blocked);
        if (await InvoiceLockedTargetAsync(ctx.Reservation.Id, first.FolioReservationRoomId, first.Page, ct) is { } invoiced)   // GATE-09 phần hoá đơn MOD-09 (F-09-06 R-09-06-45, #35)
            return StopWith(invoiced);

        var adjustments = await _transactions.GetAllAsync(x => x.ReferentId != null && ids.Contains(x.ReferentId.Value) && x.ReferentType == ReferentEdit && x.Page != FolioRules.CancelledPage, ct);
        var remains = roots.ToDictionary(x => x.Id, x => RemainOf(x, adjustments.Where(a => a.ReferentId == x.Id).ToList()));
        var reason = FolioRules.Clean(m.Reason)!;
        var created = new List<Transaction>();
        var itemRows = new Dictionary<Transaction, List<TransactionItem>>();

        switch (m.Mode)
        {
            case ModeQuantity:
            {
                var root = roots[0];
                if (root.BillType != (byte)EBillType.Default)
                    return Stop("ADJUST_SOURCE_INVALID", "Giao dịch này không điều chỉnh một phần được: dịch vụ theo từng sản phẩm, hãy điều chỉnh theo số lượng từng sản phẩm");
                var remain = remains[root.Id];
                var q = m.Quantity!.Value;
                if (q > remain.Quantity)
                    return Stop("ADJUST_EXCEEDS", "Số lượng điều chỉnh vượt số lượng còn lại của giao dịch gốc");
                var line = q == remain.Quantity
                    ? NewAdjustment(root, -q, -remain.Discount, -remain.First, -remain.Service, -remain.Tax, reason, date)
                    : NewAdjustment(root, -q, -Math.Min(FolioMath.Share(root.TotalDiscount, q, root.Quantity), remain.Discount),
                        -Math.Min(FolioMath.Share(root.TotalFirstTax, q, root.Quantity), remain.First), -Math.Min(FolioMath.Share(root.TotalService, q, root.Quantity), remain.Service),
                        -Math.Min(FolioMath.Share(root.TotalTax, q, root.Quantity), remain.Tax), reason, date);
                if (line.Total == 0)
                    return Stop("AMOUNT_ZERO", FolioRules.MsgAmountZero);   // không ghi dòng 0 đồng, không trừ số lượng còn lại
                created.Add(line);
                break;
            }

            case ModeProducts:
            {
                var root = roots[0];
                if (root.BillType != (byte)EBillType.BillItems)
                    return Stop("ADJUST_SOURCE_INVALID", "Giao dịch này không điều chỉnh một phần được: dịch vụ thường, hãy điều chỉnh theo số lượng");
                var related = adjustments.Select(x => x.Id).Append(root.Id).ToList();
                var itemList = await _items.GetAllAsync(x => related.Contains(x.TransactionId), ct);
                var rootItems = itemList.Where(x => x.TransactionId == root.Id).ToList();
                var remainByProduct = rootItems.GroupBy(x => x.ProductId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity) + itemList.Where(x => x.TransactionId != root.Id && x.ProductId == g.Key).Sum(x => x.Quantity));
                var lines = new List<TransactionItem>();
                var allRemaining = true;
                decimal value = 0;
                // CỘNG DỒN theo ProductId: hai dòng cùng sản phẩm không được vượt số lượng còn lại bằng cách tách nhỏ (R-08-02-28).
                var requested = m.Products!.Where(x => x.Quantity > 0).GroupBy(x => x.ProductId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
                foreach (var (productId, requestedQuantity) in requested)
                {
                    var template = rootItems.FirstOrDefault(x => x.ProductId == productId);
                    if (template is null || !remainByProduct.TryGetValue(productId, out var left) || requestedQuantity > left)
                        return Stop("ADJUST_EXCEEDS", $"Số lượng trả vượt số lượng còn lại của sản phẩm {template?.ProductName ?? productId.ToString()}");
                    if (requestedQuantity != left)
                        allRemaining = false;
                    var total = FolioMath.Round(template.Price * requestedQuantity);
                    value += total;
                    lines.Add(new TransactionItem
                    {
                        HotelId = root.HotelId, ProductId = template.ProductId, ProductName = template.ProductName, WarehouseId = template.WarehouseId,
                        Quantity = -requestedQuantity, Price = template.Price, Total = -total, CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId,
                    });
                }

                var remain = remains[root.Id];
                allRemaining = allRemaining && remainByProduct.Where(x => x.Value > 0).All(x => requested.TryGetValue(x.Key, out var asked) && asked == x.Value);
                var row = allRemaining
                    ? NewAdjustment(root, -1, -remain.Discount, -remain.First, -remain.Service, -remain.Tax, reason, date)
                    : NewAdjustment(root, -1, -Math.Min(FolioMath.Share(root.TotalDiscount, value, root.Price), remain.Discount),
                        -Math.Min(FolioMath.Share(root.TotalFirstTax, value, root.Price), remain.First), -Math.Min(FolioMath.Share(root.TotalService, value, root.Price), remain.Service),
                        -Math.Min(FolioMath.Share(root.TotalTax, value, root.Price), remain.Tax), reason, date);
                row.Price = value;
                created.Add(row);
                itemRows[row] = lines;
                break;
            }

            default:
            {
                if (roots.Any(x => x.BillType != (byte)EBillType.Default))
                    return Stop("ADJUST_SOURCE_INVALID", "Giao dịch này không điều chỉnh một phần được: dịch vụ theo từng sản phẩm chỉ điều chỉnh theo số lượng từng sản phẩm");
                var pool = roots.Where(x => remains[x.Id].Total > 0).Select(x => (x.Id, Remain: remains[x.Id].Total)).ToList();
                var sum = pool.Sum(x => x.Remain);
                if (pool.Count == 0 || sum <= 0)
                    return Stop("ADJUST_EXCEEDS", "Các giao dịch đã chọn không còn gì để điều chỉnh");
                var total = m.Mode == ModePercent ? FolioMath.Round(sum * m.Percent!.Value / 100m) : m.Amount!.Value;
                if (total > sum)
                    return Stop("ADJUST_EXCEEDS", "Số tiền điều chỉnh vượt tổng còn lại của các giao dịch đã chọn");
                if (total <= 0)
                    return Stop("AMOUNT_ZERO", FolioRules.MsgAmountZero);
                var shares = FolioMath.Allocate(total, pool);
                foreach (var root in roots.Where(x => shares.GetValueOrDefault(x.Id) > 0))
                {
                    var share = shares[root.Id];
                    var remain = remains[root.Id];
                    var qty = Math.Min(Math.Max(Math.Round(remain.Quantity * share / remain.Total, 3, MidpointRounding.AwayFromZero), 0.001m), remain.Quantity);
                    if (share < remain.Total && remain.Quantity <= 0.001m)
                        return Stop("ADJUST_MIN_QTY", $"Giao dịch {root.Id} chỉ còn số lượng 0.001, chỉ giảm hết được");
                    if (share == remain.Total)
                    {
                        created.Add(NewAdjustment(root, -remain.Quantity, -remain.Discount, -remain.First, -remain.Service, -remain.Tax, reason, date));
                        continue;
                    }

                    var service = FolioMath.Share(root.TotalService, share, root.Total);
                    var firstPart = FolioMath.Share(root.TotalFirstTax, share, root.Total);
                    var split = FolioMath.SplitCapped(share, firstPart, service, share - firstPart - service, remain.First, remain.Service, remain.Tax);
                    created.Add(NewAdjustment(root, -qty, -Math.Min(FolioMath.Share(root.TotalDiscount, share, root.Total), remain.Discount), -split.First, -split.Service, -split.Tax, reason, date));
                }

                break;
            }
        }

        // Kiểm trần thành tiền cho MỌI dòng TRƯỚC khi ghi dòng nào (không ghi một phần).
        if (created.Any(x => Math.Abs(x.Total) > FolioRules.MaxTotal))
            return StopAt(nameof(m.Amount), FolioRules.MsgTotalLimit);
        var effective = await CompensationRowsAsync(ctx.Reservation.Id, ct);
        if (CompensationAppearedUnderSharedLock(exclusive, effective))
            return FolioAttempt<FolioPostResultDTO>.State(FolioRules.ReasonStateChanged, FolioRules.MsgStateFallback);
        if (FolioRules.FindCompensationOver(effective, effective.Concat(created.Select((x, i) => CompensationRow(x, -1 - i))).ToList()) is { } over)
            return Stop(FolioRules.CodeCompensationOver, FolioRules.MsgCompensationOver(over.Service, over.Compensation));   // R-08-02-38: giảm dịch vụ không để đền bù vượt

        await LockStockProductsAsync([], itemRows.Values.SelectMany(x => x).Select(x => x.ProductId), timeout, ct);   // K59 (A-118, R-12-05-16): SAU khoá Transaction, TRƯỚC lần ghi đầu
        var all = new List<Transaction>();
        foreach (var row in created)
        {
            await InsertAsync(row, itemRows.GetValueOrDefault(row), ct);
            all.Add(row);
            await LogAsync("Transaction", row.Id, "PostService", [$"Điều chỉnh một phần giao dịch {row.ReferentId}: {FolioRules.FormatMoney(row.Total)}, lý do: {ChangeLogText.Quote(reason)}"]);
        }

        var bills = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
        return await FinishAsync(requestId, all, BillBalance(bills, first.FolioReservationRoomId, first.Page), date, [], ct);
    }

    /// <summary>Lý do giao dịch KHÔNG làm gốc điều chỉnh một phần được (R-08-02-26); null = hợp lệ.</summary>
    private static string? SourceReason(Transaction root)
    {
        if (root.Page == FolioRules.CancelledPage)
            return "giao dịch đã huỷ hoặc là giao dịch đảo dấu";
        if (root.Nature != 0 || root.Quantity <= 0)
            return "chỉ giao dịch doanh thu có số lượng dương";
        if (root.PostMode is { } mode && mode != 0)
            return "dòng của điều chỉnh sau Check-out, hãy ghi điều chỉnh mới bằng Điều chỉnh sau Check-out";
        if (root.ReferentType is { } referent && referent != ReferentReplace)
            return referent == ReferentEdit ? "dòng điều chỉnh, hãy huỷ dòng điều chỉnh rồi điều chỉnh lại gốc" : "giao dịch không còn hiệu lực";
        if (root.IsDiscountTrans)
            return "giao dịch giảm giá, hãy huỷ rồi ghi lại bằng hộp Giảm giá toàn đơn";
        if (root.BindingCode == FolioRules.BindingCompensation)
            return "đền bù, hãy huỷ rồi ghi lại bằng hộp ghi đền bù";
        if (root.BindingCode == FolioRules.BindingCancelFee)
            return "phí huỷ phòng, hãy huỷ rồi ghi lại ở hộp Huỷ hoặc NoShow của đơn";
        return null;
    }

    private static AdjustRemain RemainOf(Transaction root, List<Transaction> adjustments) => new(
        root.Quantity - adjustments.Sum(x => Math.Abs(x.Quantity)),
        root.TotalDiscount + adjustments.Sum(x => x.TotalDiscount),
        root.TotalFirstTax + adjustments.Sum(x => x.TotalFirstTax),
        root.TotalService + adjustments.Sum(x => x.TotalService),
        root.TotalTax + adjustments.Sum(x => x.TotalTax),
        root.Total + adjustments.Sum(x => x.Total));

    /// <summary>Dòng điều chỉnh lấy từ gốc (R-08-02-27): dịch vụ, giá, thuế, phí, Folio, trang, phòng-đơn phát sinh; số lượng và các thành phần tiền ÂM; <c>ReferentId</c> = gốc, <c>ReferentType</c> Edit; <c>Note</c> = lý do.</summary>
    private Transaction NewAdjustment(Transaction root, decimal quantity, decimal discount, decimal first, decimal service, decimal tax, string reason, DateTime date) => new()
    {
        HotelId = root.HotelId, ReservationId = root.ReservationId, UseReservationRoomId = root.UseReservationRoomId, FolioReservationRoomId = root.FolioReservationRoomId, RoomId = root.RoomId,
        ServiceId = root.ServiceId, ServiceName = root.ServiceName, BindingCode = root.BindingCode, IsDiscountTrans = root.IsDiscountTrans,
        Nature = root.Nature, PaymentKind = root.PaymentKind, IsCash = false, BillType = root.BillType, Page = root.Page,
        Price = root.Price, Quantity = quantity, TaxRate = root.TaxRate, ServiceRate = root.ServiceRate, DiscountRate = root.DiscountRate, DiscountPrice = root.DiscountPrice,
        TotalDiscount = discount, TotalFirstTax = first, TotalService = service, TotalTax = tax, Total = first + service + tax, IsNET = root.IsNET,
        ReferentId = root.Id, ReferentType = ReferentEdit, DateSystem = date, ShiftId = null, PaymentRef = null, PostMode = 0, HasRealCash = true, TaxFormulaVersion = root.TaxFormulaVersion,
        Note = reason, CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId,
    };
}
