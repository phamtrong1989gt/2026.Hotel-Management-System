using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Tầng (MOD-02 · F-02-03) — bảng DO MODULE KHÁC SỞ HỮU (module Tầng #9, sinh sau); ở module <see cref="Zone"/> chỉ là mô hình CHỈ ĐỌC để đếm tham chiếu <c>Floor.ZoneId</c> (R-02-02-11/13/14, DC-12, luật B1–B2).
/// KHÔNG có controller, dịch vụ, DTO ở đây (việc của F-02-03). Entity THEO KHÁCH SẠN (<see cref="HotelId"/>, A-10, BR-M02-002): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c> / cache danh mục.
/// <para>Cột theo <c>_architecture/sql-table/Floor.sql</c> (chép đủ cột để module Tầng dùng nguyên model). <c>Name</c> duy nhất theo <c>(HotelId, ZoneId)</c> (INV-10, BR-M02-095), <c>Code</c> duy nhất theo <c>HotelId</c> (OQ-M02-028); <see cref="ZoneId"/> cùng <see cref="HotelId"/> (kiểm ở máy chủ, BR-M02-003).
/// Bảng KHÔNG có khoá ngoại vật lý (A-60).</para>
/// </summary>
public class Floor : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — repository đặt từ ngữ cảnh; bất biến sau khi tạo (BR-M02-002).</summary>
    public int HotelId { get; set; }

    /// <summary>Khu vực (<see cref="Zone.Id"/>) cùng khách sạn; không khoá ngoại. Cột được đếm bởi hàm tham chiếu DC-12 của Khu vực (chỉ mục <c>IX_Floor_ZoneId</c>).</summary>
    public int ZoneId { get; set; }

    /// <summary>Mã tầng — duy nhất trong khách sạn.</summary>
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên tầng — duy nhất trong cùng khu vực của khách sạn.</summary>
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Thứ tự hiển thị 0..9999 (CHECK <c>CK_Floor_Order</c>), không bắt buộc duy nhất.</summary>
    public int Order { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false) — mặc định bật.</summary>
    public bool Status { get; set; } = true;

    /// <summary>Ngày tạo (AUD4, A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4, A-59) — 0 = Hệ thống.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất — NULL tới lần sửa đầu.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất — NULL tới lần sửa đầu.</summary>
    public int? UpdatedUser { get; set; }
}
