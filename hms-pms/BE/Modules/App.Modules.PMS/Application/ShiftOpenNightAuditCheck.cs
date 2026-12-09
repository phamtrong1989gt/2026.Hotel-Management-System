using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-08 <c>CA_CON_MO</c> — kiểm MOD-10 đăng ký vào GATE-05 (F-10-07 R-10-07-24, 25; F-11-02 R-11-02-25; A-114 mục 2). Lớp MỚI của module Ca (#26), KHÔNG đổi logic ca. CHỈ ĐỌC, một truy vấn theo khách sạn.
/// Phạm vi: ca chưa đóng (<c>Open</c> / <c>PendingClose</c>) của người KHÁC người thực hiện; ca của chính người bấm KHÔNG vướng (kéo qua ngày mới). Xét theo điều kiện: quá <c>MaxShiftHours</c> (CF-45) ⇒ Chặn;
/// CF-24 <c>AllowOtherShiftCarryOver</c> tắt ⇒ Chặn; CF-24 bật ⇒ Cảnh báo. Chưa có dòng cấu hình ⇒ CF-24 bật, CF-45 = 24. MOD-11 chỉ nhận mức.
/// </summary>
public sealed class ShiftOpenNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng.</summary>
    public const string IssueCode = "CA_CON_MO";

    private readonly IShiftRepository _shifts;
    private readonly IShiftSettingRepository _settings;
    private readonly IUserMappingService _userMapping;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository ca / cấu hình ca (có phạm vi khách sạn), ánh xạ tên người dùng. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="shifts">Repository ca.</param>
    /// <param name="settings">Repository cấu hình ca.</param>
    /// <param name="userMapping">Ánh xạ tên người dùng.</param>
    public ShiftOpenNightAuditCheck(IShiftRepository shifts, IShiftSettingRepository settings, IUserMappingService userMapping)
    {
        _shifts = shifts;
        _settings = settings;
        _userMapping = userMapping;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-08", "MOD-10", NightAuditGate.Close);

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var me = context.ActingUserId;
        var shifts = await _shifts.SearchAsync(
            predicate: x => x.Status != EShiftStatus.Closed && x.UserId != me,
            orderBy: q => q.OrderBy(x => x.OpenedAt).ThenBy(x => x.Id),
            select: x => new { x.Id, x.UserId, x.Status, x.OpenedAt },
            cancellationToken: ct);
        if (shifts.Count == 0)
            return NightAuditCheckResult.Pass();

        var setting = await _settings.FirstOrDefaultAsync(x => x.Id > 0, cancellationToken: ct);
        var maxHours = ShiftRules.MaxHours(setting);
        var carryOver = setting?.AllowOtherShiftCarryOver ?? true;
        var names = await NamesAsync(shifts.Select(x => x.UserId), ct);

        var issues = new List<NightAuditIssue>();
        foreach (var shift in shifts)
        {
            var name = names.GetValueOrDefault(shift.UserId, shift.UserId.ToString(System.Globalization.CultureInfo.InvariantCulture));
            var opened = NightAuditRules.Time(shift.OpenedAt);
            var overdue = ShiftRules.IsOverdue(shift.OpenedAt, context.Now, maxHours);
            var level = overdue || !carryOver ? NightAuditIssueLevel.Block : NightAuditIssueLevel.Warning;
            string message;
            if (shift.Status == EShiftStatus.PendingClose)
                message = $"Ca của {name} đang chờ duyệt đóng. Hãy duyệt hoặc từ chối yêu cầu trước khi đóng ngày.";
            else if (overdue)
                message = $"Ca của {name} mở từ {opened} đã quá {maxHours} giờ. Quản lý đóng cưỡng bức ca này trước khi đóng ngày.";
            else if (!carryOver)
                message = $"Còn ca đang mở của {name} từ {opened}. Quản lý đóng cưỡng bức ca này trước khi đóng ngày.";
            else
                message = $"Ca của {name} mở từ {opened} vẫn đang mở và sẽ kéo qua ngày mới.";
            var fixLink = shift.Status == EShiftStatus.PendingClose ? $"/main/shift?closeRequestShiftId={shift.Id}" : $"/main/shift?shiftId={shift.Id}";
            issues.Add(new NightAuditIssue(IssueCode, message, level, $"Ca {shift.Id}", shift.UserId, shift.OpenedAt, fixLink));
        }

        return NightAuditCheckResult.From(issues);
    }

    private async Task<Dictionary<int, string>> NamesAsync(IEnumerable<int> userIds, CancellationToken ct)
    {
        var refs = userIds.Distinct().Select(id => new NightAuditUserRef { UserId = id }).ToList();
        await _userMapping.MapUserObjectsAsync<NightAuditUserRef, MinApplicationUserDTO>(refs);
        ct.ThrowIfCancellationRequested();
        return refs.Where(x => x.UserObject?.DisplayName is { Length: > 0 }).ToDictionary(x => x.UserId, x => x.UserObject!.DisplayName!);
    }
}
