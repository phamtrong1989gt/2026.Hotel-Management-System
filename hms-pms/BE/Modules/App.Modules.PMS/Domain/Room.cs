using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.Core;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Phòng (MOD-02 · F-02-05) — bảng DO MODULE KHÁC SỞ HỮU (module Phòng #11, sinh sau); ở module <see cref="Zone"/> chỉ là mô hình CHỈ ĐỌC để đếm tham chiếu <c>Room.ZoneId</c> (R-02-02-10/11/13/14, DC-12, luật B1–B2);
/// module Loại phòng (#10) DÙNG LẠI NGUYÊN model + repository này để đếm <c>Room.RoomTypeId</c>. KHÔNG có controller, dịch vụ, DTO ở đây. Entity THEO KHÁCH SẠN (<see cref="HotelId"/>, A-10, BR-M02-002):
/// cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c> / cache danh mục.
/// <para>Cột theo <c>_architecture/sql-table/Room.sql</c> (chép đủ cột để các module sau dùng nguyên model); KHÔNG có <c>Name</c> (BR-M02-006 không áp dụng) — <see cref="Code"/> là số phòng, duy nhất theo <c>(HotelId, Code)</c>, vĩnh viễn.
/// <see cref="HousekeepingStatus"/> / <see cref="HousekeepingNote"/> / <see cref="HousekeepingUpdatedAt"/> do MOD-05 ghi sau khi tạo phòng (BR-M02-035); MOD-02 chỉ đặt 0 khi tạo. Được <c>Complaint.RoomId</c> tham chiếu (BR-M02-159). Bảng KHÔNG có khoá ngoại vật lý (A-60).</para>
/// </summary>
public class Room : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — repository đặt từ ngữ cảnh; bất biến sau khi tạo (BR-M02-002).</summary>
    public int HotelId { get; set; }

    /// <summary>Khu vực loại Hotel, cùng khách sạn (<see cref="Zone.Id"/>); không khoá ngoại. Cột được đếm bởi hàm tham chiếu DC-12 của Khu vực (chỉ mục <c>IX_Room_ZoneId</c>).</summary>
    public int ZoneId { get; set; }

    /// <summary>Tầng thuộc <see cref="ZoneId"/> (<see cref="Floor.Id"/>); không khoá ngoại (chỉ mục <c>IX_Room_FloorId</c>).</summary>
    public int FloorId { get; set; }

    /// <summary>Loại phòng cùng khách sạn (MOD-02 F04); không khoá ngoại. Cột được đếm bởi hàm tham chiếu DC-12 của Loại phòng (chỉ mục <c>IX_Room_RoomTypeId</c>).</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Số phòng — duy nhất trong khách sạn, vĩnh viễn.</summary>
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Trạng thái buồng phòng (MOD-05 ghi; MOD-02 chỉ đặt <see cref="EHousekeepingStatus.Dirty"/> khi tạo — BR-M02-035).</summary>
    public EHousekeepingStatus HousekeepingStatus { get; set; } = EHousekeepingStatus.Dirty;

    /// <summary>Ghi chú buồng phòng (MOD-05 ghi) — tối đa 500 ký tự; NULL = không có.</summary>
    [MaxLength(500)]
    public string? HousekeepingNote { get; set; }

    /// <summary>Thời điểm cập nhật buồng phòng gần nhất (MOD-05 ghi), công bố qua VW-07; NULL = chưa cập nhật.</summary>
    public DateTime? HousekeepingUpdatedAt { get; set; }

    /// <summary>Thứ tự hiển thị 0..9999 (CHECK <c>CK_Room_Order</c>).</summary>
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

/// <summary>Trạng thái buồng phòng của phòng (<c>tinyint</c>; MOD-02 lưu, MOD-05 ghi; BR-M02-035, enums.md; mặc định 0; giá trị mới chỉ thêm ở cuối — CR-02).</summary>
[CategoryEnum]
public enum EHousekeepingStatus : byte
{
    /// <summary>Bẩn (mặc định khi tạo phòng).</summary>
    [Display(Name = "Bẩn")]
    Dirty = 0,

    /// <summary>Đang dọn.</summary>
    [Display(Name = "Đang dọn")]
    Cleaning = 1,

    /// <summary>Sạch (đã dọn xong).</summary>
    [Display(Name = "Sạch")]
    Clean = 2,

    /// <summary>Đã kiểm (dọn xong và đã được kiểm).</summary>
    [Display(Name = "Đã kiểm")]
    Inspected = 3,

    /// <summary>Không làm phiền.</summary>
    [Display(Name = "Không làm phiền")]
    DoNotDisturb = 4,
}
