using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Giá theo ngày (MOD-04 · F01) — một dòng là giá MỘT ĐÊM của (loại phòng, nhóm nguồn khách); bảng DO MODULE KHÁC SỞ HỮU (MOD-04); ở module Loại phòng (#10) chỉ là mô hình CHỈ ĐỌC để đếm tham chiếu
/// <c>TicketPriceForDay.RoomTypeId</c> (R-02-04-13, R-02-04-20, DC-12, luật B1–B2). KHÔNG có controller, dịch vụ, DTO ở đây. Entity THEO KHÁCH SẠN (<see cref="HotelId"/>, BR-M04-001): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>.
/// <para>Cột theo <c>_architecture/sql-table/TicketPriceForDay.sql</c>; không có cột <c>Status</c> (xoá thật — OQ-M04-006). Bảng KHÔNG có khoá ngoại vật lý (A-60).</para>
/// </summary>
public class TicketPriceForDay : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — bất biến sau khi tạo (BR-M04-001).</summary>
    public int HotelId { get; set; }

    /// <summary>Nhóm nguồn khách (MOD-03), cùng khách sạn (BR-M04-077, INV-37).</summary>
    public int PartnerGroupId { get; set; }

    /// <summary>Loại phòng (<see cref="RoomType.Id"/>), cùng khách sạn (INV-16); không khoá ngoại. Cột được đếm bởi hàm tham chiếu DC-12 của Loại phòng (chỉ mục <c>IX_TicketPriceForDay_RoomTypeId</c>).</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Ngày của đêm — chỉ dùng phần ngày (CHECK <c>CK_TicketPriceForDay_Date</c>).</summary>
    public DateTime Date { get; set; }

    /// <summary>Giá một đêm (VND, số nguyên đồng 0..9,999,999,999,999; 0 là giá hợp lệ).</summary>
    [Precision(15, 2)]
    public decimal Price { get; set; }

    /// <summary>Giá đã gồm thuế phí; NULL = theo cấu hình dịch vụ ROOM_DAY (CR-14).</summary>
    public bool? IsNET { get; set; }

    /// <summary>Ngày tạo (AUD4, A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4, A-59) — 0 = Hệ thống.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Gói giá — cột chờ: NULL = gói giá mặc định; chưa dùng (A-237).</summary>
    public int? RatePlanId { get; set; }
}
