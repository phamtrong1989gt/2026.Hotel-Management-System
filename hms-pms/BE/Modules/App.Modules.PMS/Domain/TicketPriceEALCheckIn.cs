using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Phụ phí đến sớm / về muộn — tiêu đề (MOD-04 · F03) của (loại phòng, nhóm nguồn khách); các mốc nằm ở bảng con <c>TicketPriceEALCheckInItem</c>. Bảng DO MODULE KHÁC SỞ HỮU (MOD-04); ở module Loại phòng (#10) chỉ là mô hình CHỈ ĐỌC để đếm tham chiếu
/// <c>TicketPriceEALCheckIn.RoomTypeId</c> (R-02-04-13, R-02-04-20, DC-12, luật B1–B2). KHÔNG có controller, dịch vụ, DTO ở đây. Entity THEO KHÁCH SẠN (<see cref="HotelId"/>, BR-M04-001): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>.
/// <para>Cột theo <c>_architecture/sql-table/TicketPriceEALCheckIn.sql</c>; không có <c>Code</c> (BR-M04-041), không có <c>Status</c> mà dùng <see cref="IsActive"/>. Bảng KHÔNG có khoá ngoại vật lý (A-60).</para>
/// </summary>
public class TicketPriceEALCheckIn : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — bất biến sau khi tạo (BR-M04-001).</summary>
    public int HotelId { get; set; }

    /// <summary>Nhóm nguồn khách (MOD-03), cùng khách sạn (BR-M04-077, INV-37); không đổi sau lần lưu đầu.</summary>
    public int PartnerGroupId { get; set; }

    /// <summary>Loại phòng (<see cref="RoomType.Id"/>), cùng khách sạn (INV-16); không khoá ngoại; không đổi sau lần lưu đầu. Cột được đếm bởi hàm tham chiếu DC-12 của Loại phòng (chỉ mục <c>IX_TicketPriceEALCheckIn_RoomTypeId</c>).</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Tên tiêu đề — bắt buộc, ≤ 200, duy nhất trong khách sạn (BR-M04-042).</summary>
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>1 = tham gia tra giá (luôn 0 khi thêm — BR-M04-088); tối đa một tiêu đề đang bật cho mỗi (khách sạn, loại phòng, nhóm nguồn khách).</summary>
    public bool IsActive { get; set; }

    /// <summary>Ngày tạo (AUD4, A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4, A-59) — 0 = Hệ thống.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }
}
