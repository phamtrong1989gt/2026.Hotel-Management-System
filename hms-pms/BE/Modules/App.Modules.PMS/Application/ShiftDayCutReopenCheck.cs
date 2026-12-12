using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Modules.Identity.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// Kiểm MOD-10 đăng ký vào GATE-06 (F-10-07 R-10-07-33, 34; A-126 mục 2, 4). CHỈ ĐỌC, một truy vấn mốc + một truy vấn ca theo khách sạn; KHÔNG đọc <c>NightAuditLog</c> (R-10-07-32).
/// <list type="bullet">
/// <item>Mở lại ngày: T = <c>CutAt</c> của dòng <c>ShiftDayCut</c> có <c>NightAuditLogId</c> LỚN NHẤT (R-10-07-4). Chưa có dòng nào ⇒ <c>CA_CHUA_NHAN_SU_KIEN</c> mức CẢNH BÁO (A-126 — OQ-M10-043: khách sạn có Close
/// từ trước F-10-07); dòng mới nhất là Reopen ⇒ <c>CA_CHUA_NHAN_SU_KIEN</c> Chặn; ngược lại mỗi ca có <c>OpenedAt</c> &gt; T ⇒ <c>CA_SAU_DONG_NGAY</c> Chặn (ca mở không sau T không tính, kể cả còn mở / đóng sau T).</item>
/// <item>Sửa ngày hệ thống (<c>SetDate</c>): mỗi ca mở hoặc đóng ở ngày hệ thống từ <c>FromDate</c> trở đi ⇒ <c>CA_TU_NGAY_SUA</c> Chặn; không dùng <c>ShiftDayCut</c>.</item>
/// </list>
/// Chi tiết sắp giờ mở ca tăng dần (R-10-07-13).
/// </summary>
public sealed class ShiftDayCutReopenCheck : INightAuditCheck
{
    private readonly IShiftDayCutRepository _dayCuts;
    private readonly IShiftRepository _shifts;
    private readonly IUserMappingService _userMapping;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository mốc / ca (có phạm vi khách sạn), ánh xạ tên người dùng. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="dayCuts">Repository mốc đóng ngày.</param>
    /// <param name="shifts">Repository ca.</param>
    /// <param name="userMapping">Ánh xạ tên người dùng.</param>
    public ShiftDayCutReopenCheck(IShiftDayCutRepository dayCuts, IShiftRepository shifts, IUserMappingService userMapping)
    {
        _dayCuts = dayCuts;
        _shifts = shifts;
        _userMapping = userMapping;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new(ShiftDayCutRules.AfterDayCut, ShiftDayCutRules.Module, NightAuditGate.Reopen);

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Operation == ENightAuditAction.SetDate)
            return await FromDateAsync(context.BusinessDate.Date, ct);

        var latest = (await _dayCuts.SearchTopAsync(1, null, q => q.OrderByDescending(x => x.NightAuditLogId), cancellationToken: ct)).FirstOrDefault();
        if (latest is null)   // A-126 / OQ-M10-043: chưa nhận mốc nào ⇒ CẢNH BÁO, không chặn
            return NightAuditCheckResult.From([new NightAuditIssue(ShiftDayCutRules.EventNotReceived, ShiftDayCutRules.NoCutMessage, NightAuditIssueLevel.Warning)]);
        if (latest.Action == ENightAuditAction.Reopen)
            return NightAuditCheckResult.From([new NightAuditIssue(ShiftDayCutRules.EventNotReceived, ShiftDayCutRules.LatestReopenMessage, NightAuditIssueLevel.Block)]);

        var cutAt = latest.CutAt;
        var shifts = await _shifts.SearchAsync(
            predicate: x => x.OpenedAt > cutAt,
            orderBy: q => q.OrderBy(x => x.OpenedAt).ThenBy(x => x.Id),
            select: x => new { x.Id, x.UserId, x.OpenedAt },
            cancellationToken: ct);
        if (shifts.Count == 0)
            return NightAuditCheckResult.Pass();
        var names = await ShiftNightAuditText.NamesAsync(_userMapping, shifts.Select(x => x.UserId), ct);
        return NightAuditCheckResult.From(shifts.Select(x => new NightAuditIssue(ShiftDayCutRules.AfterDayCut,
            ShiftDayCutRules.AfterDayCutMessage(ShiftNightAuditText.Name(names, x.UserId), x.OpenedAt, latest.BusinessDate), NightAuditIssueLevel.Block,
            $"Ca {ShiftNightAuditText.Number(x.Id)}", x.UserId, x.OpenedAt, ShiftNightAuditText.ShiftLink(x.Id))));
    }

    /// <summary>[Rule] R-10-07-34: ca mở hoặc đóng từ ngày hệ thống <paramref name="fromDate"/> trở đi — xét NGÀY HỆ THỐNG của ca (<c>BusinessDate</c>, <c>ClosedBusinessDate</c>), ca cũ chưa có thì lấy giờ đồng hồ (UTC+7);
    /// ca thuộc ngày hệ thống trước đó KHÔNG vướng dù mở muộn hơn theo đồng hồ (ngày hệ thống chạy sau), ca mở trước đó và chưa đóng KHÔNG vướng.</summary>
    private async Task<NightAuditCheckResult> FromDateAsync(DateTime fromDate, CancellationToken ct)
    {
        var shifts = await _shifts.SearchAsync(
            predicate: x => (x.BusinessDate ?? x.OpenedAt) >= fromDate || (x.ClosedBusinessDate ?? x.ClosedAt) >= fromDate,
            orderBy: q => q.OrderBy(x => x.OpenedAt).ThenBy(x => x.Id),
            select: x => new { x.Id, x.UserId, x.OpenedAt },
            cancellationToken: ct);
        if (shifts.Count == 0)
            return NightAuditCheckResult.Pass();
        var names = await ShiftNightAuditText.NamesAsync(_userMapping, shifts.Select(x => x.UserId), ct);
        return NightAuditCheckResult.From(shifts.Select(x => new NightAuditIssue(ShiftDayCutRules.FromEditedDate,
            ShiftDayCutRules.FromEditedDateMessage(ShiftNightAuditText.Name(names, x.UserId), x.OpenedAt, fromDate), NightAuditIssueLevel.Block,
            $"Ca {ShiftNightAuditText.Number(x.Id)}", x.UserId, x.OpenedAt, ShiftNightAuditText.ShiftLink(x.Id))));
    }
}
