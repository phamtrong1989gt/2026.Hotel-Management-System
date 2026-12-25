using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Kiểm NA-31 của MOD-07 đăng ký vào GATE-05 (Đóng ngày) — F-07-04 R-07-04-18, 23…29: phòng-đơn ĐANG Checkin từ trước giờ chạy − 15 phút mà chưa có hồ sơ khai báo còn hiệu lực ⇒ MỘT vướng mức CẢNH BÁO
/// mã <c>KHAI_BAO_THIEU_HO_SO</c> với đúng câu của đặc tả (KHÔNG chặn đóng ngày). Chỉ đọc, một truy vấn dạng tập (module #37).
/// </summary>
/// <remarks>Khuôn <see cref="NightAuditIssue"/> không có «dòng chi tiết» con: ≤ 200 dòng nhóm theo đơn (R-07-04-25) chưa diễn đạt được — FixLink mở thẻ Phòng đang ở chưa có hồ sơ (GAP, báo điều phối).</remarks>
public sealed class DeclarationMissingRecordNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng (R-07-04-23).</summary>
    public const string IssueCode = "KHAI_BAO_THIEU_HO_SO";

    /// <summary>Đường dẫn sửa: màn Nhắc khai báo quá hạn (thẻ Phòng đang ở chưa có hồ sơ — R-07-04-25).</summary>
    public const string FixLink = "/main/declaration/overdue";

    private readonly IStayDeclarationRepository _declarations;

    /// <summary>Hàm làm gì: khởi tạo kiểm. Tham số: repository hồ sơ (chỉ đọc). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="declarations">Hồ sơ khai báo.</param>
    public DeclarationMissingRecordNightAuditCheck(IStayDeclarationRepository declarations)
    {
        _declarations = declarations;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-31", "MOD-07", NightAuditGate.Close);

    /// <summary>Hàm làm gì: câu vướng của R-07-04-23. Tham số: số phòng. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="count">Số phòng đang ở chưa có hồ sơ.</param>
    /// <returns>Thông điệp.</returns>
    public static string Message(int count)
        => $"Còn {count} phòng đang ở chưa có hồ sơ khai báo lưu trú. Hồ sơ có thể chưa được tạo: mở Khai báo lưu trú, bấm Làm mới dữ liệu rồi kiểm tra lại.";

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(context);
        var rooms = await _declarations.FindCheckedInRoomsWithoutDeclarationAsync(ReservationActualTimeRules.ActualNow(context.Now, context.BusinessDate).AddMinutes(-DeclarationRules.MissingRecordGraceMinutes), ct);   // R-07-04-23 (ĐỔI 2026-12-23): so với ActualCheckInTime ?? CheckInTime (mốc ngày hệ thống)
        if (rooms.Count == 0) return NightAuditCheckResult.Pass();
        return NightAuditCheckResult.From([new NightAuditIssue(IssueCode, Message(rooms.Count), NightAuditIssueLevel.Warning, null, null, null, FixLink)]);
    }
}
