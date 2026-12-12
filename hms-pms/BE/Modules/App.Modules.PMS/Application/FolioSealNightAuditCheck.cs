using System.Globalization;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-34 <c>NIEM_PHONG_LECH</c> (Cảnh báo cao, người thực hiện trống) + bốn số niêm phong — kiểm MOD-08 đăng ký vào GATE-05 (F-08-09 R-08-09-63; F-11-02 R-11-02-44; A-114 mục 2). Lớp MỚI của module Folio. CHỈ ĐỌC.
/// Niêm phong của ngày d tính từ sổ cái: số giao dịch <c>DateSystem</c> = d (kể cả đảo dấu, trang 100), tổng <c>Total</c> doanh thu (<c>Nature</c> 0), thanh toán (<c>Nature</c> 1), tiền mặt (<c>IsCash</c>); giữ dấu lưu (DC-09);
/// phiếu thu công nợ không tính. Dòng Close mới nhất chưa bị Mở lại có niêm phong ⇒ tính lại cho ngày đó rồi so, lệch số nào là một vướng; Close cũ không có niêm phong ⇒ Đạt. Luôn trả bốn số của D (chủ cổng ghi vào dòng Close).
/// </summary>
public sealed class FolioSealNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng.</summary>
    public const string IssueCode = "NIEM_PHONG_LECH";

    private const byte NatureRevenue = 0;
    private const byte NaturePayment = 1;

    private readonly ITransactionRepository _transactions;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository giao dịch (có phạm vi khách sạn). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="transactions">Repository giao dịch.</param>
    public FolioSealNightAuditCheck(ITransactionRepository transactions) => _transactions = transactions;

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-34", "MOD-08", NightAuditGate.Close);

    /// <inheritdoc />
    /// <remarks>Rà soát dữ liệu (F-11-06, A-135 mục 3 — THÊM ở đợt 3 của #24): NA-34 «Theo ngày» (R-11-06-15): chế độ Scan nhận LatestOpenClose = dòng Close chưa bị Mở lại CỦA ngày D (null khi D chưa đóng ⇒ đạt), so niêm phong đã lưu với sổ cái hiện tại của D.</remarks>
    public bool SupportsScan => true;

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var seal = await SealOfAsync(context.BusinessDate, ct);
        var issues = new List<NightAuditIssue>();
        if (context.LatestOpenClose is { SealTransactionCount: not null } previous)
        {
            var recomputed = await SealOfAsync(previous.Date, ct);
            var day = NightAuditRules.Day(previous.Date);
            Compare(issues, day, "Số giao dịch", previous.SealTransactionCount, recomputed.TransactionCount);
            Compare(issues, day, "Doanh thu", previous.SealRevenue, recomputed.Revenue);
            Compare(issues, day, "Thanh toán", previous.SealPayment, recomputed.Payment);
            Compare(issues, day, "Tiền mặt", previous.SealCash, recomputed.Cash);
        }

        return NightAuditCheckResult.From(issues, seal);
    }

    /// <summary>[Rule] R-08-09-63: bốn số của MỘT ngày — không phụ thuộc trang, Folio hay đơn.</summary>
    private async Task<NightAuditSeal> SealOfAsync(DateTime date, CancellationToken ct)
    {
        var from = date.Date;
        var to = from.AddDays(1);
        // A-123(3): đếm / cộng trong CSDL (không nạp dòng).
        // Lệnh chia ghi thêm dòng vào NGÀY của phiếu gốc (tổng bằng 0) — không đếm, để chia phiếu của ngày đã đóng không làm lệch niêm phong.
        var count = await _transactions.CountAsync(x => x.DateSystem >= from && x.DateSystem < to && x.PostMode != FolioRules.PostModeSplit, ct);
        if (count == 0)
            return new NightAuditSeal(0, 0, 0, 0);
        var revenue = await _transactions.SumAsync(x => x.DateSystem >= from && x.DateSystem < to && x.Nature == NatureRevenue, x => x.Total, ct);
        var payment = await _transactions.SumAsync(x => x.DateSystem >= from && x.DateSystem < to && x.Nature == NaturePayment, x => x.Total, ct);
        var cash = await _transactions.SumAsync(x => x.DateSystem >= from && x.DateSystem < to && x.IsCash, x => x.Total, ct);
        return new NightAuditSeal(count, revenue, payment, cash);
    }

    private static void Compare(List<NightAuditIssue> issues, string day, string label, decimal? stored, decimal actual)
    {
        if (stored is null || stored.Value == actual)
            return;
        issues.Add(new NightAuditIssue(IssueCode,
            $"Niêm phong ngày {day} lệch ở {label}: đã lưu {stored.Value.ToString("N2", CultureInfo.InvariantCulture)}, tính lại {actual.ToString("N2", CultureInfo.InvariantCulture)}. Cần hỗ trợ kỹ thuật.",
            NightAuditIssueLevel.HighWarning, $"Ngày {day}"));
    }
}
