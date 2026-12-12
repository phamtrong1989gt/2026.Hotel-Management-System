using System.Globalization;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-30 của MOD-09 đăng ký vào GATE-05 (Đóng ngày) và Rà soát dữ liệu — F-09-06 R-09-06-47…54 (DEV CHỐT 2b của #35, A-147). Ba phần, mức CẢNH BÁO (không chặn Đóng ngày, không cần lý do):
/// (a) <c>HOA_DON_LECH_NGUON</c> · (b) <c>HOA_DON_KY_CHUA_PHAT_HANH</c> · (c) <c>HOA_DON_NHAP_TON</c>. Luôn trả MỘT kết quả kể cả khi đạt (NA-32; chủ cổng ghi dòng Đạt / Cảnh báo, tổng, thời gian).
/// Mỗi vướng một hoá đơn: <c>ActorUser</c> = <c>UpdatedUser</c> (trống thì <c>CreatedUser</c>), <c>ActedAt</c> tương ứng, <c>FixLink</c> kèm Id hoá đơn; ≤ 200 dòng chi tiết + đếm thật do <see cref="NightAuditCheckResult.From"/>.
/// CHỈ ĐỌC, dạng tập (<see cref="EInvoiceNightCheckQuery"/> — cùng điều kiện với bộ lọc «Kiểm Đóng ngày»); không người mua / số giấy tờ / payload (R-09-06-51).
/// </summary>
public sealed class EInvoiceNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng phần (a).</summary>
    public const string CodeSourceMismatch = "HOA_DON_LECH_NGUON";

    /// <summary>Mã vướng phần (b).</summary>
    public const string CodeSignedNotIssued = "HOA_DON_KY_CHUA_PHAT_HANH";

    /// <summary>Mã vướng phần (c).</summary>
    public const string CodeDraftPending = "HOA_DON_NHAP_TON";

    /// <summary>Màn «Hoá đơn nháp» (F-09-01) — tham số <c>id</c> mở hộp chi tiết của hoá đơn.</summary>
    public const string DraftLink = "/main/e-invoice?id=";

    /// <summary>Màn «Chờ ký và đã ký» (F-09-02) — tham số <c>id</c>.</summary>
    public const string SignedLink = "/main/e-invoice/sign?id=";

    /// <summary>Màn «Đã phát hành» (F-09-03) — tham số <c>id</c>.</summary>
    public const string IssuedLink = "/main/e-invoice/issued?id=";

    /// <summary>Đường dẫn chi tiết ở chức năng này cho hoá đơn Adjusted kèm nhãn «Cần hỗ trợ kỹ thuật» (R-09-06-20, 50) — [AI-PROPOSED].</summary>
    public const string SupportLink = "/main/e-invoice-log?support=1&id=";

    private readonly EInvoiceNightCheckQuery _query;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: bộ truy vấn chung của NA-30. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="query">Điều kiện chung (R-09-06-11).</param>
    public EInvoiceNightAuditCheck(EInvoiceNightCheckQuery query) => _query = query;

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-30", "MOD-09", NightAuditGate.Close);

    /// <inheritdoc />
    /// <remarks>R-09-06-53: Rà soát dữ liệu chạy CHỈ phần (a) theo khoảng ký nửa mở (<c>DayStartAt</c>, <c>DayEndAt</c>] của ngày được chọn do chủ cổng truyền; (b) và (c) xét trạng thái hiện tại nên không chạy.</remarks>
    public bool SupportsScan => true;

    /// <inheritdoc />
    /// <remarks>[Rule] R-09-06-47…52; R-09-06-54 (chưa có dữ liệu ⇒ Đạt, tổng 0). [Side-effect] Chỉ đọc.</remarks>
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(context);
        var day = NightAuditRules.Day(context.BusinessDate);
        var issues = new List<NightAuditIssue>();

        // (a) Lệch nguồn — ký trong (DayStartAt, DayEndAt] (R-09-06-47).
        var mismatches = await _query.SourceMismatchesAsync(context.DayStartAt, context.DayEndAt, ct);
        var groupA = $"Có {mismatches.Count} hoá đơn ký trong ngày {day} có tổng tiền khác tổng giao dịch nguồn. Hoá đơn đã ký không sửa được, hãy huỷ hoặc thay thế.";
        issues.AddRange(mismatches.Select(x => new NightAuditIssue(CodeSourceMismatch,
            $"{Number(x.InvoiceNumber)} ({x.Status.ToDisplayName()}) ký lúc {At(x.SignedAt)}: tổng tiền {FolioRules.FormatMoney(x.TotalAmount)}, tổng giao dịch nguồn {FolioRules.FormatMoney(x.SourceTotal)}, chênh lệch {FolioRules.FormatMoney(x.TotalAmount - x.SourceTotal)}",
            NightAuditIssueLevel.Warning, groupA, x.UpdatedUser ?? x.CreatedUser, x.UpdatedDate ?? x.CreatedDate,
            Link(x.Status, x.Id))));

        if (context.Mode != NightAuditCheckMode.Scan)
        {
            // (b) Ký chưa phát hành quá 24 giờ — mọi hoá đơn Signed (R-09-06-48).
            var stuck = await _query.SignedTooLongAsync(context.Now, ct);
            var groupB = $"Có {stuck.Count} hoá đơn đã ký quá 24 giờ mà chưa phát hành. Hãy phát hành, đối soát hoặc huỷ hoá đơn đã ký.";
            issues.AddRange(stuck.Select(x => new NightAuditIssue(CodeSignedNotIssued,
                $"{Number(x.InvoiceNumber)} ký lúc {At(x.SignedAt)}, tổng tiền {FolioRules.FormatMoney(x.TotalAmount)}, đã thử phát hành {x.IssueAttemptCount} lần" + (x.IssueUnknownResult ? ", chưa rõ kết quả, hãy đối soát" : string.Empty),
                NightAuditIssueLevel.Warning, groupB, x.UpdatedUser ?? x.CreatedUser, x.UpdatedDate ?? x.CreatedDate, Link(EInvoiceStatus.Signed, x.Id))));

            // (c) Nháp của đơn hoàn tất trong ngày D (R-09-06-49) — chạy vì #34 đã có lối ký (R-09-06-54 «khi đợt sau thêm F-09-02 các kiểm tự có kết quả»).
            var drafts = await _query.DraftsOfCompletedOrdersAsync(DateOnly.FromDateTime(context.BusinessDate), ct);
            if (drafts.Count > 0)
            {
                var ids = drafts.Keys.ToList();
                var rows = new List<EInvoice>();
                foreach (var chunk in ids.Chunk(EInvoiceNightCheckQuery.Chunk))
                    rows.AddRange(await _query.InvoicesAsync(chunk, ct));
                var groupC = $"Có {rows.Count} hoá đơn nháp của đơn hoàn tất trong ngày {day} chưa ký. Hãy ký hoặc xoá nháp.";
                issues.AddRange(rows.OrderBy(x => x.Id).Select(x => new NightAuditIssue(CodeDraftPending,
                    $"Nháp số {x.Id}, tổng tiền {FolioRules.FormatMoney(x.TotalAmount)}, đơn hoàn tất ngày {drafts[x.Id]:dd/MM/yyyy}",
                    NightAuditIssueLevel.Warning, groupC, x.UpdatedUser ?? x.CreatedUser, x.UpdatedDate ?? x.CreatedDate, Link(EInvoiceStatus.Draft, x.Id))));
            }
        }

        return issues.Count == 0 ? NightAuditCheckResult.Pass() : NightAuditCheckResult.From(issues);
    }

    /// <summary>Hàm làm gì: lối sửa theo trạng thái hoá đơn — mở đúng màn đang giữ hoá đơn đó. Tham số: trạng thái, mã hoá đơn. Trả về: đường dẫn tương đối. Tác dụng phụ: không.</summary>
    private static string Link(EInvoiceStatus status, int id) => status switch
    {
        EInvoiceStatus.Draft => DraftLink,
        EInvoiceStatus.Signed => SignedLink,
        EInvoiceStatus.Adjusted => SupportLink,
        _ => IssuedLink,
    } + id.ToString(CultureInfo.InvariantCulture);

    /// <summary>Hàm làm gì: nhãn hoá đơn của dòng vướng («Hoá đơn [số]» hoặc «Hoá đơn chưa có số» — R-09-06-51). Tham số: số hoá đơn. Trả về: nhãn. Tác dụng phụ: không.</summary>
    private static string Number(string? invoiceNumber) => string.IsNullOrWhiteSpace(invoiceNumber) ? "Hoá đơn chưa có số" : $"Hoá đơn {invoiceNumber}";

    /// <summary>Hàm làm gì: thời điểm ký dạng dd/MM/yyyy HH:mm:ss (trống khi chưa ký). Tham số: thời điểm. Trả về: chữ. Tác dụng phụ: không.</summary>
    private static string At(DateTime? value) => value is { } at ? at.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture) : string.Empty;
}
