using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Phòng-đơn (MOD-06 · M06-F02) — một dòng cho MỖI phòng trong đơn; bảng DO MODULE KHÁC SỞ HỮU (MOD-06, module Đặt phòng sinh sau); ở module Loại phòng (#10) chỉ là mô hình CHỈ ĐỌC để đếm tham chiếu
/// <c>ReservationRoom.RoomTypeId</c> (R-02-04-13, R-02-04-20, DC-12, luật B1–B2). KHÔNG có controller, dịch vụ, DTO ở đây. Entity THEO KHÁCH SẠN (<see cref="HotelId"/>, A-10, BR-M06-002): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c>.
/// <para>Cột theo <c>_architecture/sql-table/ReservationRoom.sql</c> (chép đủ cột để MOD-06 dùng nguyên model); trạng thái / hình thức thuê dùng enum <see cref="EReservationRoomStatus"/> / <see cref="ERentalType"/> (khai ở <c>Reservation.cs</c>), trạng thái buồng phòng cũ dùng <see cref="EHousekeepingStatus"/> (khai ở <c>Room.cs</c>).
/// Bảng KHÔNG có khoá ngoại vật lý (A-60) và không có thao tác xoá (BR-M06-005).</para>
/// </summary>
public class ReservationRoom : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Đơn cha (<see cref="Reservation.Id"/>); <c>HotelId</c> kế thừa của đơn (BR-M06-002).</summary>
    public int ReservationId { get; set; }

    /// <summary>Khách sạn (A-10) — chép từ đơn lúc ghi, bất biến (BR-M06-002); <see cref="RoomTypeId"/> và <see cref="RoomId"/> phải cùng khách sạn (BR-M06-001).</summary>
    public int HotelId { get; set; }

    /// <summary>Loại phòng (<see cref="RoomType.Id"/>); không khoá ngoại. Cột được đếm bởi hàm tham chiếu DC-12 của Loại phòng (chỉ mục <c>IX_ReservationRoom_RoomTypeId</c>).</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Phòng (<see cref="Room.Id"/>); NULL tới khi xếp phòng (BR-M06-061).</summary>
    public int? RoomId { get; set; }

    /// <summary>Trạng thái phòng-đơn — phòng-đơn mới luôn là Booked (BR-M06-003).</summary>
    public EReservationRoomStatus Status { get; set; } = EReservationRoomStatus.Booked;

    /// <summary>Hình thức thuê (ngày / giờ) — bằng hình thức của đơn.</summary>
    public ERentalType RentalType { get; set; }

    /// <summary>Ngày giờ nhận dự kiến.</summary>
    public DateTime CheckInTime { get; set; }

    /// <summary>Ngày giờ trả dự kiến.</summary>
    public DateTime CheckOutTime { get; set; }

    /// <summary>Số khách người lớn mỗi phòng, 0..100 (mặc định theo <see cref="RoomType.GuestNumber"/> do máy chủ điền).</summary>
    public int Adults { get; set; }

    /// <summary>Trẻ em, 0..100.</summary>
    public int Childrens { get; set; }

    /// <summary>Em bé, 0..100.</summary>
    public int Babies { get; set; }

    /// <summary>Có bữa sáng.</summary>
    public bool IsBreakfast { get; set; }

    /// <summary>Ghi chú — tối đa 1000 ký tự; NULL = không có.</summary>
    [MaxLength(1000)]
    public string? Note { get; set; }

    /// <summary>
    /// true: giá lấy từ bảng giá; false: phòng-đơn tạo / thêm bằng giá thủ công và còn ít nhất một đêm giá thủ công (<c>ReservationRoomPrice.IsManual</c>). Cờ HIỂN THỊ / nhật ký:
    /// đêm MỚI (đổi ngày, bù lúc Check-in) LUÔN tra bảng giá bất kể cờ này (decisions #97, 2026-12-04).
    /// </summary>
    public bool IsDefaultPrice { get; set; } = true;

    /// <summary>Giá nhập MỘT giá cho mọi đêm lúc tạo khi <see cref="IsDefaultPrice"/> = false (VND, số nguyên đồng 0..9,999,999,999,999); nhập theo đêm ⇒ 0 (R-06-02-12). Chỉ để xem — KHÔNG dùng làm giá đêm mới (decisions #97).</summary>
    [Precision(15, 2)]
    public decimal Price { get; set; }

    /// <summary>Giờ vào thực (UTC+7), ghi khi Check-in; NULL = chưa xảy ra.</summary>
    public DateTime? ActualCheckInTime { get; set; }

    /// <summary>Giờ rời thực (UTC+7), ghi khi Check-out; NULL = chưa xảy ra.</summary>
    public DateTime? ActualCheckOutTime { get; set; }

    /// <summary>Giờ chuẩn nhận phòng của khách sạn sao vào phòng-đơn lúc tạo (cột <c>time(0)</c>); NULL = dùng giờ chuẩn hiện hành.</summary>
    public TimeOnly? StdCheckInTime { get; set; }

    /// <summary>Giờ chuẩn trả phòng (cột <c>time(0)</c>), như <see cref="StdCheckInTime"/>.</summary>
    public TimeOnly? StdCheckOutTime { get; set; }

    /// <summary>Ngày hệ thống lúc <see cref="Status"/> đổi lần gần nhất; NULL = chưa đổi lần nào (BR-M06-012).</summary>
    public DateOnly? StatusDateSystem { get; set; }

    /// <summary>Giá trị cũ của <see cref="StatusDateSystem"/> ngay trước lần đổi, để hoàn tác khôi phục (BR-M06-012).</summary>
    public DateOnly? PrevStatusDateSystem { get; set; }

    /// <summary>Thời điểm (UTC+7) <see cref="Status"/> đổi gần nhất; NULL = chưa đổi.</summary>
    public DateTime? StatusChangedAt { get; set; }

    /// <summary>Trạng thái buồng phòng của phòng ngay TRƯỚC khi Check-out đặt Dirty (0..4); NULL = chưa Check-out hoặc đã hoàn tác.</summary>
    public EHousekeepingStatus? PrevHousekeepingStatus { get; set; }

    /// <summary>Số lần hoàn tác Check-in (BR-M06-110).</summary>
    public int CheckInUndoCount { get; set; }

    /// <summary>Ngày tạo (AUD4, A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4, A-59) — 0 = Hệ thống.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất — cũng là mốc chống sửa đồng thời (BR-M06-206).</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Gói giá — cột chờ: NULL = gói giá mặc định; chưa dùng (A-237).</summary>
    public int? RatePlanId { get; set; }
}
