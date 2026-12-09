using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Modules.Identity.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-13 — kiểm MOD-10 đăng ký vào GATE-05 (F-10-07 R-10-07-28…30; A-126 mục 2). CHỈ ĐỌC, dạng tập: ca <c>Closed</c> có <c>ClosedAt</c> trong (<c>DayStartAt</c>, <c>DayEndAt</c>] (R-10-07-32), rồi các truy vấn GOM ở CSDL qua
/// <see cref="IShiftAuditQueries"/> (A-123(3): Sum / Count theo <c>ShiftId</c>, không nạp dòng giao dịch / khoản / lần sửa). Mỗi ca tối đa ba vướng, sắp <c>ClosedAt</c> tăng dần:
/// (a) <c>CA_DONG_LECH_SO_LIEU</c> Cảnh báo CẦN LÝ DO — tiền kỳ vọng tính lại (CÙNG luật <see cref="ShiftMovementTotals"/> — dùng chung với <c>MovementTotalsAsync</c> — và thu / chi tiền mặt <c>IsCash</c> + <c>HasRealCash</c> như <c>TransactionCashReader</c>) khác số đã lưu;
/// (b) <c>CA_THIEU_GIAI_TRINH</c> Cảnh báo — chỉ ca đóng thường: chênh lệch khác 0 thiếu lý do, hoặc vượt ngưỡng đã lưu lúc đóng (ca cũ: CF-05 hiện hành) mà thiếu người duyệt;
/// (c) <c>CA_GHI_SAU_DEM_DAU</c> Cảnh báo — (c1, đóng thường) khoản / lần sửa ghi hoặc huỷ sau <c>FirstCountedAt</c>, (c2) số đếm cuối khác số đếm đầu; ca cũ không có <c>FirstCountedAt</c> không vướng.
/// </summary>
public sealed class ShiftClosedAuditNightAuditCheck : INightAuditCheck
{
    private readonly IShiftRepository _shifts;
    private readonly IShiftAuditQueries _audit;
    private readonly IShiftSettingRepository _settings;
    private readonly IUserMappingService _userMapping;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository ca / cấu hình ca (có phạm vi khách sạn), truy vấn gom MOD-10, ánh xạ tên. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="shifts">Repository ca.</param>
    /// <param name="audit">Truy vấn gom ở CSDL.</param>
    /// <param name="settings">Repository cấu hình ca.</param>
    /// <param name="userMapping">Ánh xạ tên người dùng.</param>
    public ShiftClosedAuditNightAuditCheck(IShiftRepository shifts, IShiftAuditQueries audit, IShiftSettingRepository settings, IUserMappingService userMapping)
    {
        _shifts = shifts;
        _audit = audit;
        _settings = settings;
        _userMapping = userMapping;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-13", ShiftDayCutRules.Module, NightAuditGate.Close);

    /// <inheritdoc />
    /// <remarks>Rà soát dữ liệu (F-11-06, A-135 mục 3 — THÊM ở đợt 3 của #24): NA-13 «Theo ngày» (R-11-06-15): ca có ClosedAt trong (DayStartAt, DayEndAt] của D — Rà soát truyền hai mốc của ngày D.</remarks>
    public bool SupportsScan => true;

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(context);
        var start = context.DayStartAt;
        var end = context.DayEndAt;
        var shifts = await _shifts.SearchAsync(
            predicate: x => x.Status == EShiftStatus.Closed && x.ClosedAt > start && x.ClosedAt <= end,
            orderBy: q => q.OrderBy(x => x.ClosedAt).ThenBy(x => x.Id),
            cancellationToken: ct);
        if (shifts.Count == 0)
            return NightAuditCheckResult.Pass();

        var ids = shifts.Select(x => x.Id).ToArray();
        var cash = await _audit.CashByShiftAsync(ids, ct);
        var moves = await _audit.MovementTotalsAsync(ids, ct);
        var late = await _audit.LateRecordCountsAsync(shifts.Where(x => x.CloseKind == EShiftCloseKind.Normal).Select(x => x.Id).ToArray(), ct);   // (c1) chỉ ca đóng thường
        var setting = await _settings.FirstOrDefaultAsync(x => x.Id > 0, cancellationToken: ct);

        var findings = shifts.Select(shift =>
        {
            var sums = cash.GetValueOrDefault(shift.Id) ?? new ShiftCashSums(0m, 0m);
            var mv = moves.GetValueOrDefault(shift.Id) ?? new ShiftMovementSums(0m, 0m);
            var recomputed = ShiftRules.Expected(shift.OpeningCash, sums.CashIn, sums.CashOut, mv.Drop, mv.Payout);
            return new ShiftClosedAuditFinding(shift, recomputed, shift.ExpectedCash != recomputed, MissingExplanation(shift, setting), late.GetValueOrDefault(shift.Id),
                shift.FirstCountedAt is not null && shift.FirstCountedCash is { } first && shift.CountedCash is { } counted && first != counted);
        }).ToList();

        var mismatch = findings.Where(x => x.Mismatch).ToList();
        var unexplained = findings.Where(x => x.Unexplained).ToList();
        var afterCount = findings.Where(x => x.LateCount > 0 || x.Recounted).ToList();
        if (mismatch.Count == 0 && unexplained.Count == 0 && afterCount.Count == 0)
            return NightAuditCheckResult.Pass();

        var names = await ShiftNightAuditText.NamesAsync(_userMapping,
            shifts.Select(x => x.UserId).Concat(shifts.Where(x => x.ClosedByUserId.HasValue).Select(x => x.ClosedByUserId!.Value)), ct);
        var dayText = NightAuditRules.Day(context.BusinessDate);
        var issues = new List<NightAuditIssue>();
        foreach (var f in findings)
        {
            var s = f.Shift;
            var owner = ShiftNightAuditText.Name(names, s.UserId);
            var head = $"Ca {ShiftNightAuditText.Number(s.Id)} của {owner}, đóng lúc {ShiftRules.FormatTime(s.ClosedAt!.Value)} bởi {ShiftNightAuditText.Name(names, s.ClosedByUserId)}";
            var group = $"Ca {ShiftNightAuditText.Number(s.Id)}";
            var link = ShiftNightAuditText.ShiftLink(s.Id);
            if (f.Mismatch)
            {
                var saved = s.ExpectedCash is { } e ? ShiftRules.FormatMoney(e) : "trống";
                var message = $"{head}, lưu tiền kỳ vọng {saved} nhưng tính lại từ giao dịch được {ShiftRules.FormatMoney(f.Recomputed)}. "
                              + $"Ngày {dayText} có {ShiftNightAuditText.Number(mismatch.Count)} ca lệch số liệu, {ShiftNightAuditText.Number(mismatch.Count(x => x.Shift.UserId == s.UserId))} ca của {owner}. Cần hỗ trợ kỹ thuật.";
                issues.Add(new NightAuditIssue(ShiftDayCutRules.ClosedMismatch, message, NightAuditIssueLevel.ReasonWarning, group, s.UserId, s.ClosedAt, link));
            }
            if (f.Unexplained)
            {
                var threshold = Threshold(s, setting) is { } t ? ShiftRules.FormatMoney(t) : "trống";
                var message = $"{head}, có chênh lệch {ShiftRules.FormatMoney(s.Difference ?? 0m)} mà thiếu lý do chênh lệch, hoặc vượt ngưỡng {threshold} mà thiếu người duyệt. "
                              + $"Ngày {dayText} có {ShiftNightAuditText.Number(unexplained.Count)} ca thiếu giải trình, {ShiftNightAuditText.Number(unexplained.Count(x => x.Shift.UserId == s.UserId))} ca của {owner}.";
                issues.Add(new NightAuditIssue(ShiftDayCutRules.MissingExplanation, message, NightAuditIssueLevel.Warning, group, s.UserId, s.ClosedAt, link));
            }
            if (f.LateCount > 0 || f.Recounted)
            {
                var first = s.FirstCountedCash is { } fc ? ShiftRules.FormatMoney(fc) : "trống";
                var last = s.CountedCash is { } cc ? ShiftRules.FormatMoney(cc) : "trống";
                var message = $"Ca của {owner} có {ShiftNightAuditText.Number(f.LateCount)} khoản ghi sau lần đếm đầu lúc {ShiftRules.FormatTime(s.FirstCountedAt!.Value)} "
                              + $"hoặc số đếm cuối khác số đếm lần đầu ({first} và {last}).";
                issues.Add(new NightAuditIssue(ShiftDayCutRules.AfterFirstCount, message, NightAuditIssueLevel.Warning, group, s.UserId, s.ClosedAt, link));
            }
        }
        return NightAuditCheckResult.From(issues);
    }

    /// <summary>[Rule] R-10-07-29: ngưỡng của ca = ngưỡng ĐÃ LƯU lúc đóng (<c>ThresholdAtCloseSet</c>); ca cũ chưa lưu ⇒ CF-05 hiện hành. Trống ⇒ không xét phần ngưỡng.</summary>
    private static decimal? Threshold(Shift shift, ShiftSetting? setting) => shift.ThresholdAtCloseSet ? shift.ThresholdAtClose : setting?.DifferenceThreshold;

    /// <summary>[Rule] R-10-07-29: chỉ ca đóng thường; chênh lệch khác 0 thiếu lý do, hoặc |chênh lệch| &gt; ngưỡng (bằng ngưỡng không vướng) mà thiếu người duyệt.</summary>
    private static bool MissingExplanation(Shift shift, ShiftSetting? setting)
    {
        if (shift.CloseKind != EShiftCloseKind.Normal)
            return false;
        var difference = shift.Difference ?? 0m;
        var noReason = difference != 0m && string.IsNullOrWhiteSpace(shift.DifferenceReason);
        var noApprover = ShiftRules.NeedsApproval(difference, Threshold(shift, setting)) && shift.ApprovedByUserId is null;
        return noReason || noApprover;
    }
}
