using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Modules.Identity.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-14 <c>CA_NGUOI_DONG_QUA_24H</c> (mức Cảnh báo) — kiểm MOD-10 đăng ký vào GATE-05 (F-10-07 R-10-07-31; A-126 mục 2). CHỈ ĐỌC: ca chưa đóng (<c>Open</c> / <c>PendingClose</c>) của CHÍNH người thực hiện
/// lệnh Đóng ngày có <c>OpenedAt</c> cách giờ chạy HƠN <c>MaxShiftHours</c> giờ (CF-45, mặc định 24; đúng bằng chưa vướng; không phụ thuộc CF-24). Tối đa MỘT vướng (mỗi người một ca chưa đóng mỗi khách sạn).
/// Cảnh báo không chặn; <c>FixLink</c> luôn là F-10-02 kèm <c>ShiftId</c>. Ca của người khác thuộc NA-08 (<see cref="ShiftOpenNightAuditCheck"/>).
/// </summary>
public sealed class ShiftOwnOverdueNightAuditCheck : INightAuditCheck
{
    private readonly IShiftRepository _shifts;
    private readonly IShiftSettingRepository _settings;
    private readonly IUserMappingService _userMapping;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository ca / cấu hình ca (có phạm vi khách sạn), ánh xạ tên người dùng. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="shifts">Repository ca.</param>
    /// <param name="settings">Repository cấu hình ca.</param>
    /// <param name="userMapping">Ánh xạ tên người dùng.</param>
    public ShiftOwnOverdueNightAuditCheck(IShiftRepository shifts, IShiftSettingRepository settings, IUserMappingService userMapping)
    {
        _shifts = shifts;
        _settings = settings;
        _userMapping = userMapping;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-14", ShiftDayCutRules.Module, NightAuditGate.Close);

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(context);
        var me = context.ActingUserId;
        var shift = (await _shifts.SearchTopAsync(1, x => x.Status != EShiftStatus.Closed && x.UserId == me, q => q.OrderBy(x => x.OpenedAt).ThenBy(x => x.Id), cancellationToken: ct)).FirstOrDefault();
        if (shift is null)
            return NightAuditCheckResult.Pass();

        var setting = await _settings.FirstOrDefaultAsync(x => x.Id > 0, cancellationToken: ct);
        var maxHours = ShiftRules.MaxHours(setting);
        if (!ShiftRules.IsOverdue(shift.OpenedAt, context.Now, maxHours))
            return NightAuditCheckResult.Pass();

        var names = await ShiftNightAuditText.NamesAsync(_userMapping, [shift.UserId], ct);
        var name = ShiftNightAuditText.Name(names, shift.UserId);
        var head = $"Ca của {name} mở từ {ShiftRules.FormatTime(shift.OpenedAt)} đã quá {ShiftNightAuditText.Number(maxHours)} giờ, ";
        var message = shift.Status == EShiftStatus.PendingClose
            ? head + "đang chờ duyệt đóng và sẽ kéo qua ngày mới. Hãy nhờ quản lý duyệt hoặc rút yêu cầu đóng ca."
            : head + "vẫn đang mở và sẽ kéo qua ngày mới. Hãy đóng ca hoặc bàn giao ca.";
        return NightAuditCheckResult.From([new NightAuditIssue(ShiftDayCutRules.OwnOverdue, message, NightAuditIssueLevel.Warning, $"Ca {ShiftNightAuditText.Number(shift.Id)}",
            shift.UserId, shift.OpenedAt, ShiftNightAuditText.ShiftLink(shift.Id))]);
    }
}
