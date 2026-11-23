using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Số phòng khả dụng theo loại phòng, chốt lúc Đóng ngày (MOD-11 · F02) — CHỈ GHI THÊM, không sửa, không xoá (BR-M11-060); bảng DO MODULE KHÁC SỞ HỮU (MOD-11); ở module Loại phòng (#10) chỉ là mô hình CHỈ ĐỌC để đếm tham chiếu
/// <c>NightAuditAvailability.RoomTypeId</c> (R-02-04-13, R-02-04-20, DC-12, luật B1–B2). KHÔNG có controller, dịch vụ, DTO ở đây.
/// <para>KHÔNG có <c>HotelId</c> (khách sạn suy ra từ dòng nhật ký Close mang <see cref="NightAuditLogId"/>) ⇒ KHÔNG cài <c>IHotelScoped</c>, repository là repository thường; khoá chính TỔ HỢP <c>(NightAuditLogId, RoomTypeId)</c> (không có <c>Id</c>) khai ở <c>NightAuditAvailabilityConfiguration</c>.
/// Đếm theo <see cref="RoomTypeId"/> (RoomType.Id duy nhất toàn hệ thống). Cột theo <c>_architecture/sql-table/NightAuditAvailability.sql</c>; KHÔNG có bốn cột kiểm toán, KHÔNG có <c>Status</c>. Bảng KHÔNG có khoá ngoại vật lý (A-60).</para>
/// </summary>
public class NightAuditAvailability : IAggregateRoot
{
    /// <summary>Mã dòng Close của nhật ký đóng ngày (một phần khoá chính tổ hợp; BR-M11-060).</summary>
    public int NightAuditLogId { get; set; }

    /// <summary>Loại phòng (<see cref="RoomType.Id"/>) — một phần khoá chính tổ hợp; không khoá ngoại. Cột được đếm bởi hàm tham chiếu DC-12 của Loại phòng (chỉ mục <c>IX_NightAuditAvailability_RoomTypeId</c>).</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Số phòng đang sử dụng thuộc khu vực cho thuê phòng, không có khoá hiệu lực tại ngày vừa đóng; từ 0 trở lên, không sửa sau khi ghi.</summary>
    public int AvailableRooms { get; set; }
}
