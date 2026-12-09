using System.Globalization;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// <c>GIAO_DICH_NGAY_MOI</c> (Chặn) — kiểm MOD-08 đăng ký vào GATE-06 (F-08-09 R-08-09-64, 65; F-11-03 R-11-03-15; A-114 mục 2). Lớp MỚI của module Folio. CHỈ ĐỌC.
/// Giao dịch HIỆU LỰC mang <c>DateSystem</c> từ <c>FromDate</c>: không ở trang 100, không là dòng đảo dấu (<c>ReferentType</c> CreateCancel) và chưa có dòng đảo dấu trỏ về; cộng phiếu thu công nợ GỐC (<c>Kind</c> 0)
/// chưa bị đảo; phiếu đảo (<c>Kind</c> 1) không bao giờ tính. Có dòng điều chỉnh sau đóng ngày (<c>PostMode</c> 1) ⇒ câu riêng (R-08-09-65).
/// </summary>
public sealed class FolioNewDayReopenCheck : INightAuditCheck
{
    /// <summary>Mã vướng (cũng là mã kiểm ở GATE-06).</summary>
    public const string IssueCode = "GIAO_DICH_NGAY_MOI";

    private const byte ReferentCreateCancel = 1;
    private const byte PostModeAdjustment = 1;
    private const byte ReceiptOriginal = 0;

    private readonly ITransactionRepository _transactions;
    private readonly IPartnerReceiptRepository _receipts;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository giao dịch, phiếu thu công nợ. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="transactions">Repository giao dịch.</param>
    /// <param name="receipts">Repository phiếu thu công nợ.</param>
    public FolioNewDayReopenCheck(ITransactionRepository transactions, IPartnerReceiptRepository receipts)
    {
        _transactions = transactions;
        _receipts = receipts;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new(IssueCode, "MOD-08", NightAuditGate.Reopen);

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var from = context.BusinessDate.Date;
        var rows = await _transactions.SearchAsync(
            predicate: x => x.DateSystem >= from,
            select: x => new { x.Id, x.Page, x.ReferentType, x.ReferentId, x.PostMode },
            cancellationToken: ct);
        var reversed = rows.Where(x => x.ReferentType == ReferentCreateCancel && x.ReferentId != null).Select(x => x.ReferentId!.Value).ToHashSet();
        var effective = rows.Where(x => x.Page != FolioRules.CancelledPage && x.ReferentType != ReferentCreateCancel && !reversed.Contains(x.Id)).ToList();

        // A-123(3): chỉ phiếu GỐC từ FromDate, rồi chỉ phiếu đảo TRỎ VỀ các phiếu đó (phiếu đảo có thể mang ngày khác) — không nạp toàn lịch sử.
        var originals = await _receipts.SearchAsync(predicate: x => x.DateSystem >= from && x.Kind == ReceiptOriginal, select: x => x.Id, cancellationToken: ct);
        var reversedReceipts = originals.Count == 0
            ? []
            : (await _receipts.SearchAsync(predicate: x => x.ReversesReceiptId != null && originals.Contains(x.ReversesReceiptId.Value), select: x => x.ReversesReceiptId!.Value, cancellationToken: ct)).ToHashSet();
        var openReceipts = originals.Count(x => !reversedReceipts.Contains(x));

        var total = effective.Count + openReceipts;
        if (total == 0)
            return NightAuditCheckResult.Pass();

        var day = NightAuditRules.Day(from);
        var adjustments = effective.Count(x => x.PostMode == PostModeAdjustment);
        var message = adjustments > 0
            ? $"Từ ngày {day} đã có {total.ToString(CultureInfo.InvariantCulture)} giao dịch còn hiệu lực, trong đó {adjustments.ToString(CultureInfo.InvariantCulture)} giao dịch điều chỉnh sau đóng ngày không huỷ được nên không mở lại ngày hoặc sửa ngày được; hãy sửa tiếp bằng Điều chỉnh sau Check-out hoặc sau đóng ngày"
            : $"Từ ngày {day} đã có {total.ToString(CultureInfo.InvariantCulture)} giao dịch còn hiệu lực, không mở lại ngày hoặc sửa ngày được; huỷ hết các giao dịch đó thì làm lại được";
        return NightAuditCheckResult.From([new NightAuditIssue(IssueCode, message, NightAuditIssueLevel.Block, $"Từ ngày {day}", null, null, "/main/folio")]);
    }
}
