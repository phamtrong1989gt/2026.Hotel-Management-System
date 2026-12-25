using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Modules.Category.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Kiểm NA-05 của MOD-07 đăng ký vào GATE-05 (Đóng ngày) — F-07-04 R-07-04-21, 26…29: đếm hồ sơ QUÁ HẠN tại giờ chạy (kể cả dòng thiếu khách) TẠI CSDL (A-130 mục 5) ⇒ MỘT vướng mức CẢNH BÁO
/// mã <c>KHAI_BAO_QUA_HAN</c> với đúng câu của đặc tả (KHÔNG chặn đóng ngày); bằng 0 ⇒ Đạt. Không họ tên / số giấy tờ. Chỉ đọc (module #37).
/// </summary>
/// <remarks>Khuôn <see cref="NightAuditIssue"/> không có «dòng chi tiết» con: ≤ 200 dòng nhóm theo đơn (R-07-04-22) chưa diễn đạt được — xem danh sách đầy đủ ở FixLink (GAP, báo điều phối).</remarks>
public sealed class DeclarationOverdueNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng.</summary>
    public const string IssueCode = "KHAI_BAO_QUA_HAN";

    /// <summary>Đường dẫn sửa: màn Nhắc khai báo quá hạn, lọc Quá hạn.</summary>
    public const string FixLink = "/main/declaration/overdue";

    private static readonly EStayDeclarationStatus[] _undeclared = [EStayDeclarationStatus.Incomplete, EStayDeclarationStatus.Ready, EStayDeclarationStatus.Exported, EStayDeclarationStatus.Error];

    private readonly IStayDeclarationRepository _declarations;
    private readonly IStayDeclarationSettingRepository _settings;
    private readonly INationalityRepository _nationalities;

    /// <summary>Hàm làm gì: khởi tạo kiểm. Tham số: repository hồ sơ, cấu hình, quốc tịch của lõi (đều chỉ đọc). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="declarations">Hồ sơ khai báo.</param>
    /// <param name="settings">Cấu hình khai báo.</param>
    /// <param name="nationalities">Quốc tịch.</param>
    public DeclarationOverdueNightAuditCheck(IStayDeclarationRepository declarations, IStayDeclarationSettingRepository settings, INationalityRepository nationalities)
    {
        _declarations = declarations;
        _settings = settings;
        _nationalities = nationalities;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-05", "MOD-07", NightAuditGate.Close);

    /// <summary>
    /// Hàm làm gì: câu vướng của R-07-04-21. Tham số: bốn số đếm. Trả về: câu. Tác dụng phụ: không.
    /// </summary>
    /// <param name="counts">Số đếm quá hạn.</param>
    /// <returns>Thông điệp.</returns>
    public static string Message(StayDeclarationOverdueCounts counts)
    {
        ArgumentNullException.ThrowIfNull(counts);
        return $"Còn {counts.Overdue} hồ sơ khai báo lưu trú quá hạn ({counts.OverdueVietnam} khách Việt Nam, {counts.OverdueForeign} khách nước ngoài, {counts.OverdueNoGuest} chưa có khách). Hãy khai báo hoặc xử lý trước khi đóng ngày.";
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Quá hạn theo R-07-04-9 (trừ Đã khai báo, hết hiệu lực, đã dọn, Cần huỷ khai báo, diện miễn R-07-04-11); hạn theo cấu hình hiện hành (R-07-04-7) tại giờ chạy của chủ cổng.</remarks>
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(context);
        var setting = await _settings.FirstOrDefaultAsync(x => x.Id > 0, cancellationToken: ct);
        var values = setting is null ? DeclarationSettingDefaults.Values : DeclarationSettingValues.From(setting);
        var nationalities = await _nationalities.GetAllAsync(x => x.Id > 0, ct);
        var counts = await _declarations.CountOverdueAsync(
            new StayDeclarationFilter { Statuses = _undeclared, ExcludeCleared = true, ExcludeCheckinReverted = true },
            DeclarationRules.DeadlineQuery(values, nationalities, ReservationActualTimeRules.ActualNow(context.Now, context.BusinessDate)), ct);   // R-07-04-21 (ĐỔI 2026-12-23): giờ nghiệp vụ của ngày D
        if (counts.Overdue == 0) return NightAuditCheckResult.Pass();
        return NightAuditCheckResult.From([new NightAuditIssue(IssueCode, Message(counts), NightAuditIssueLevel.Warning, null, null, null, FixLink)]);
    }
}
