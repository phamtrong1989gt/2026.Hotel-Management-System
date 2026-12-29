using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Kiểm NA-31 của MOD-07 đăng ký vào GATE-05 (Đóng ngày) — F-07-04 R-07-04-18, 23…29: còn khách (hoặc phòng đang ở chưa nhập khách) CHƯA CÓ hồ sơ khai báo lưu trú (<see cref="DeclarationMissingRecords"/>) ⇒ MỘT vướng mức
/// CẢNH BÁO mã <c>KHAI_BAO_THIEU_HO_SO</c> (KHÔNG chặn đóng ngày). Tính theo TỪNG KHÁCH từ 2026-12-29: phòng đã có hồ sơ của người khác và khách đã trả phòng vẫn được thấy. Chỉ đọc (module #37).
/// </summary>
/// <remarks>Khuôn <see cref="NightAuditIssue"/> không có «dòng chi tiết» con: ≤ 200 dòng nhóm theo đơn (R-07-04-25) chưa diễn đạt được — FixLink mở màn Khai báo lưu trú, nút «Làm mới N phòng còn thiếu hồ sơ» ở đầu màn (GAP, báo điều phối).</remarks>
public sealed class DeclarationMissingRecordNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng (R-07-04-23).</summary>
    public const string IssueCode = "KHAI_BAO_THIEU_HO_SO";

    /// <summary>Đường dẫn sửa: màn Khai báo lưu trú, nơi có nút làm mới các phòng còn thiếu hồ sơ (R-07-04-25).</summary>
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

    /// <summary>Hàm làm gì: câu vướng của R-07-04-23. Tham số: số đếm (phải còn thiếu). Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="missing">Phần chưa có hồ sơ.</param>
    /// <returns>Thông điệp.</returns>
    public static string Message(DeclarationMissingRecords missing)
    {
        ArgumentNullException.ThrowIfNull(missing);
        var guests = $"{missing.GuestCount} khách của {missing.GuestRoomCount} phòng";
        var empty = $"{missing.EmptyRoomCount} phòng đang ở (chưa nhập khách)";
        var who = missing.EmptyRoomCount == 0 ? guests : missing.GuestCount == 0 ? empty : $"{guests} và {empty}";
        return $"Còn {who} chưa có hồ sơ khai báo lưu trú. Hồ sơ có thể chưa được tạo: mở Khai báo lưu trú, bấm Làm mới dữ liệu rồi kiểm tra lại.";
    }

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(context);
        var missing = await DeclarationMissingRecords.CountAsync(_declarations, context.Now, context.BusinessDate, ct);
        if (missing.RoomCount == 0) return NightAuditCheckResult.Pass();
        return NightAuditCheckResult.From([new NightAuditIssue(IssueCode, Message(missing), NightAuditIssueLevel.Warning, null, null, null, FixLink)]);
    }
}
