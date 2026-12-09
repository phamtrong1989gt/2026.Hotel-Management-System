using App.Modules.PMS.Persistence;
using PTCore.Modules.Identity.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-12 (D48) — kiểm MOD-10 đăng ký vào GATE-05 (F-10-07 R-10-07-27; A-126 mục 2). CHỈ ĐỌC, MỘT truy vấn lọc ở CSDL (<see cref="IShiftAuditQueries.TransactionLinkIssuesAsync"/>: giao dịch ngày D nối trái
/// với <c>Shift</c> cùng khách sạn, chỉ trả dòng vướng — A-123(3)); mỗi giao dịch tối đa hai vướng:
/// (a) <c>GIAO_DICH_GAN_CA_SAI</c> Cảnh báo CẦN LÝ DO: ca đã <c>Closed</c> và giao dịch ghi SAU <c>ClosedAt</c>, hoặc ca không thuộc khách sạn này;
/// (b) <c>GIAO_DICH_KHAC_CHU_CA</c> Cảnh báo: <c>CreatedUser</c> khác chủ ca (giao dịch đảo dấu do huỷ mang ca của người huỷ nên khớp).
/// <para>[AI-PROPOSED] decisions #25: ca KHÔNG thấy trong khách sạn đang chọn (khác khách sạn / không còn) ⇒ vướng (a) mà không đọc chéo khách sạn; (b) chỉ xét ca thấy được.</para>
/// </summary>
public sealed class ShiftTransactionLinkNightAuditCheck : INightAuditCheck
{
    private readonly IShiftAuditQueries _audit;
    private readonly IUserMappingService _userMapping;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: truy vấn gom MOD-10 (có phạm vi khách sạn), ánh xạ tên người dùng. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="audit">Truy vấn gom ở CSDL.</param>
    /// <param name="userMapping">Ánh xạ tên người dùng.</param>
    public ShiftTransactionLinkNightAuditCheck(IShiftAuditQueries audit, IUserMappingService userMapping)
    {
        _audit = audit;
        _userMapping = userMapping;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-12", ShiftDayCutRules.Module, NightAuditGate.Close);

    /// <inheritdoc />
    /// <remarks>Rà soát dữ liệu (F-11-06, A-135 mục 3 — THÊM ở đợt 3 của #24): NA-12 «Theo ngày» (R-11-06-10): giao dịch DateSystem = D gắn ca sai / khác chủ ca — đọc theo ngày.</remarks>
    public bool SupportsScan => true;

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(context);
        var day = context.BusinessDate.Date;
        var rows = await _audit.TransactionLinkIssuesAsync(day, ct);
        if (rows.Count == 0)
            return NightAuditCheckResult.Pass();

        var wrong = rows.Where(x => x.WrongShift).ToList();
        var other = rows.Where(x => x.OtherOwner).ToList();
        var names = await ShiftNightAuditText.NamesAsync(_userMapping,
            rows.Select(x => x.CreatedUser).Concat(other.Select(x => x.OwnerUserId!.Value)), ct);
        var dayText = NightAuditRules.Day(day);
        var wrongPerUser = wrong.GroupBy(x => x.CreatedUser).ToDictionary(g => g.Key, g => g.Count());
        var otherPerUser = other.GroupBy(x => x.CreatedUser).ToDictionary(g => g.Key, g => g.Count());

        var issues = new List<NightAuditIssue>();
        foreach (var x in rows)
        {
            var creator = ShiftNightAuditText.Name(names, x.CreatedUser);
            var id = ShiftNightAuditText.Number(x.TransactionId);
            var group = $"Giao dịch {id}";
            if (x.WrongShift)
            {
                var closedText = x.ClosedAt is { } closedAt ? ShiftRules.FormatTime(closedAt) : "không rõ";
                var message = $"Giao dịch {id} ngày {dayText} của {creator} ghi lúc {ShiftRules.FormatTime(x.CreatedDate)} gắn ca {ShiftNightAuditText.Number(x.ShiftId)} không hợp lệ "
                              + $"(ca đã đóng lúc {closedText}, hoặc ca thuộc khách sạn khác). Ngày {dayText} có {ShiftNightAuditText.Number(wrong.Count)} giao dịch gắn ca sai, "
                              + $"{ShiftNightAuditText.Number(wrongPerUser[x.CreatedUser])} giao dịch của {creator}. Cần hỗ trợ kỹ thuật.";
                // R-10-07-15: ca thuộc khách sạn khác không mở được từ khách sạn đang chọn ⇒ lối sửa là giao dịch của MOD-08.
                var link = x.ShiftFound ? ShiftNightAuditText.ShiftLink(x.ShiftId) : ShiftNightAuditText.TransactionLink(x.TransactionId);
                issues.Add(new NightAuditIssue(ShiftDayCutRules.WrongShift, message, NightAuditIssueLevel.ReasonWarning, group, x.CreatedUser, x.CreatedDate, link));
            }
            if (x.OtherOwner)
            {
                var owner = ShiftNightAuditText.Name(names, x.OwnerUserId);
                var message = $"Giao dịch {id} ngày {dayText} do {creator} ghi nhưng gắn ca {ShiftNightAuditText.Number(x.ShiftId)} của {owner}. "
                              + $"Ngày {dayText} có {ShiftNightAuditText.Number(other.Count)} giao dịch như vậy, {ShiftNightAuditText.Number(otherPerUser[x.CreatedUser])} giao dịch của {creator}.";
                issues.Add(new NightAuditIssue(ShiftDayCutRules.OtherOwner, message, NightAuditIssueLevel.Warning, group, x.CreatedUser, x.CreatedDate, ShiftNightAuditText.ShiftLink(x.ShiftId)));
            }
        }
        return NightAuditCheckResult.From(issues);
    }
}
