using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-08 <c>CA_CON_MO</c> — kiểm MOD-10 đăng ký vào GATE-05 (F-10-07 R-10-07-24, 25; F-11-02 R-11-02-25; A-114 mục 2). Lớp MỚI của module Ca (#26), KHÔNG đổi logic ca. CHỈ ĐỌC, một truy vấn theo khách sạn.
/// Phạm vi: ca chưa đóng (<c>Open</c> / <c>PendingClose</c>) của người KHÁC người thực hiện. Từ #47 (theo mô hình OPERA: đóng hết ca rồi mới sang ngày) MỌI ca như vậy đều ⇒ Chặn, không còn mức Cảnh báo «kéo qua ngày mới»
/// và không còn phân nhánh theo số giờ (CF-24 đã bỏ khỏi «Tham số ca»). Ca của chính người bấm do NA-14 (<see cref="ShiftOwnOpenNightAuditCheck"/>) xét. MOD-11 chỉ nhận mức.
/// </summary>
public sealed class ShiftOpenNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng.</summary>
    public const string IssueCode = "CA_CON_MO";

    private readonly IShiftRepository _shifts;
    private readonly IUserMappingService _userMapping;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository ca (có phạm vi khách sạn), ánh xạ tên người dùng. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="shifts">Repository ca.</param>
    /// <param name="userMapping">Ánh xạ tên người dùng.</param>
    public ShiftOpenNightAuditCheck(IShiftRepository shifts, IUserMappingService userMapping)
    {
        _shifts = shifts;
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
            select: x => new { x.Id, x.UserId, x.Status, x.OpenedAt, x.BusinessDate },
            cancellationToken: ct);
        if (shifts.Count == 0)
            return NightAuditCheckResult.Pass();

        var names = await NamesAsync(shifts.Select(x => x.UserId), ct);

        var issues = new List<NightAuditIssue>();
        foreach (var shift in shifts)
        {
            var name = names.GetValueOrDefault(shift.UserId, shift.UserId.ToString(System.Globalization.CultureInfo.InvariantCulture));
            var message = shift.Status == EShiftStatus.PendingClose
                ? $"Ca của {name} đang chờ duyệt đóng. Hãy duyệt hoặc từ chối yêu cầu trước khi đóng ngày."
                : $"Còn ca đang mở của {name} từ {ShiftRules.FormatAt(shift.BusinessDate, shift.OpenedAt)}. Hãy đóng ca đó trước khi đóng ngày.";
            var fixLink = shift.Status == EShiftStatus.PendingClose ? $"/main/shift?closeRequestShiftId={shift.Id}" : $"/main/shift?shiftId={shift.Id}";
            issues.Add(new NightAuditIssue(IssueCode, message, NightAuditIssueLevel.Block, $"Ca {shift.Id}", shift.UserId, shift.OpenedAt, fixLink));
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
