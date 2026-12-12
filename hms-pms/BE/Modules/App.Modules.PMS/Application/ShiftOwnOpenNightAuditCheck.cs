using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-14 <c>CA_CUA_MINH_CON_MO</c> — kiểm MOD-10 đăng ký vào GATE-05 (F-10-07 R-10-07-31; A-126 mục 2). CHỈ ĐỌC: ca chưa đóng (<c>Open</c> / <c>PendingClose</c>) của CHÍNH người thực hiện lệnh Đóng ngày.
/// Từ #47 (mô hình OPERA: đóng hết ca rồi mới sang ngày) có ca là ⇒ Chặn, KHÔNG còn điều kiện quá <c>MaxShiftHours</c> và KHÔNG còn mức Cảnh báo «ca kéo qua ngày mới».
/// Từ #48 đổi tên lớp (cũ <c>ShiftOwnOverdueNightAuditCheck</c>) và mã vướng (cũ <c>CA_NGUOI_DONG_QUA_24H</c>) cho khớp nghĩa; NA-14 vẫn là một cặp của MOD-10 (MOD-11 NA-32 kiểm theo cặp, không theo mã vướng). Tối đa MỘT vướng (mỗi người một ca chưa đóng mỗi khách sạn); <c>FixLink</c> luôn là F-10-02 kèm <c>ShiftId</c>. Ca của người khác thuộc NA-08 (<see cref="ShiftOpenNightAuditCheck"/>).
/// </summary>
public sealed class ShiftOwnOpenNightAuditCheck : INightAuditCheck
{
    private readonly IShiftRepository _shifts;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository ca (có phạm vi khách sạn). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="shifts">Repository ca.</param>
    public ShiftOwnOpenNightAuditCheck(IShiftRepository shifts) => _shifts = shifts;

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

        var message = shift.Status == EShiftStatus.PendingClose
            ? "Ca của bạn đang chờ duyệt đóng. Hãy nhờ quản lý duyệt hoặc rút yêu cầu đóng ca trước khi đóng ngày."
            : "Bạn còn ca đang mở. Hãy đóng ca trước khi đóng ngày.";
        return NightAuditCheckResult.From([new NightAuditIssue(ShiftDayCutRules.OwnOpen, message, NightAuditIssueLevel.Block, $"Ca {ShiftNightAuditText.Number(shift.Id)}",
            shift.UserId, shift.OpenedAt, ShiftNightAuditText.ShiftLink(shift.Id))]);
    }
}
