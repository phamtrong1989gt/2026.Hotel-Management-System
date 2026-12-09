using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật «MÃ KHÔNG ĐỔI ĐƯỢC SAU KHI TẠO» DÙNG CHUNG cho mọi danh mục của PMS (dev 2026-12-09: «các danh mục cần toàn vẹn dữ liệu, không sửa xoá vô tội vạ dẫn đến mất số liệu báo cáo»; CSDL không có khoá ngoại nên máy chủ giữ):
/// lệnh Sửa mang <c>Code</c> khác mã đang lưu ⇒ TỪ CHỐI <see cref="ErrorCode"/> «Mã không đổi được sau khi tạo» dưới ô <see cref="Field"/>, không ghi gì. So sau khi bỏ khoảng trắng đầu / cuối, PHÂN BIỆT hoa thường (đổi «vip» → «VIP» cũng là đổi).
/// Áp cho: Zone, Floor, RoomType, Room, Partner, PartnerGroup, Unit, GuestClass, BookingStatus, Payment, Warehouse, AdvancedNote, ComplaintCategory, Product, Service, ServiceType, NotificationTemplate. Hotel là NGOẠI LỆ (Code = mã đơn vị <c>adm.Department</c>, F-02-01).
/// <para>Hợp đồng ổn định: các dịch vụ gọi <see cref="Check{T}"/> ngay sau bước khoá lạc quan của lệnh Sửa; FE khoá ô Mã nên lỗi này chỉ gặp khi gọi thẳng API (hoặc client cũ).</para>
/// <para>Ngoại lệ về cách so: NotificationTemplate CHỈ dùng chung <see cref="Message"/> / <see cref="Field"/> và tự so Mã bằng <c>OrdinalIgnoreCase</c> (lệnh của nó đã bỏ khoảng trắng và đổi CHỮ HOA ở setter; Mã null = không gửi = KHÔNG đổi) ở bước đứng TRƯỚC so <c>RowVersion</c> (mẫu này không có <c>ExpectedUpdatedDate</c>);
/// 16 danh mục còn lại gọi <see cref="Check{T}"/> / <see cref="IsChanged"/>: so <c>Ordinal</c> sau khi bỏ khoảng trắng đầu / cuối, null coi như rỗng nên KHÁC mã đang lưu.</para>
/// </summary>
public static class CatalogCodeLock
{
    /// <summary>Tên trường gắn vào phản hồi lỗi (<c>APIResponse.Field</c>) — giao diện đặt lỗi dưới ô Mã; trùng tên thuộc tính <c>Code</c> của lệnh Sửa.</summary>
    public const string Field = "Code";

    /// <summary>Nhãn truy vết của lỗi (tài liệu / test; <c>APIResponse.ErrorCode</c> là enum đóng của lõi nên giao diện phân biệt bằng <c>Message</c> + <c>Field</c>).</summary>
    public const string ErrorCode = "CODE_IMMUTABLE";

    /// <summary>Câu báo khi lệnh Sửa mang Mã khác mã đang lưu (dev 2026-12-09).</summary>
    public const string Message = "Mã không đổi được sau khi tạo";

    /// <summary>
    /// Hàm làm gì: Mã gửi lên có KHÁC mã đang lưu không. Tham số: <paramref name="stored"/> — mã đang lưu; <paramref name="requested"/> — mã lệnh Sửa mang. Trả về: true khi khác (sau khi bỏ khoảng trắng đầu / cuối, phân biệt hoa thường; null coi như rỗng).
    /// Tác dụng phụ: không.
    /// </summary>
    /// <param name="stored">Mã đang lưu.</param>
    /// <param name="requested">Mã của lệnh Sửa.</param>
    /// <returns>true khi Mã bị đổi.</returns>
    public static bool IsChanged(string? stored, string? requested)
        => !string.Equals((stored ?? string.Empty).Trim(), (requested ?? string.Empty).Trim(), StringComparison.Ordinal);

    /// <summary>
    /// Hàm làm gì: kiểm Mã của lệnh Sửa. Tham số: <paramref name="stored"/> — mã đang lưu; <paramref name="requested"/> — mã lệnh Sửa mang. Trả về: <c>null</c> khi Mã không đổi (cho đi tiếp); phản hồi lỗi
    /// <see cref="Message"/> (field <see cref="Field"/>) khi Mã bị đổi. Tác dụng phụ: không.
    /// </summary>
    /// <typeparam name="T">Kiểu dữ liệu của phản hồi lỗi.</typeparam>
    /// <param name="stored">Mã đang lưu.</param>
    /// <param name="requested">Mã của lệnh Sửa.</param>
    /// <returns>Phản hồi lỗi hoặc null.</returns>
    public static APIResponse<T>? Check<T>(string? stored, string? requested)
        => IsChanged(stored, requested) ? APIResponseWith<T>.WithMessage(false, Message, Field) : null;
}
