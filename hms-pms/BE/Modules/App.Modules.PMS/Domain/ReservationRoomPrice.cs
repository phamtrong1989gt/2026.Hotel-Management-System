using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Dòng giá theo đêm của phòng-đơn (MOD-06) — bảng DO MODULE KHÁC SỞ HỮU (MOD-06); ở module Phòng (#11) chỉ là mô hình CHỈ ĐỌC để ĐẾM tham chiếu <c>ReservationRoomPrice.RoomId</c> (R-02-05-14, DC-12; luật B1–B2).
/// KHÔNG có controller, dịch vụ, DTO ở đây. Entity THEO KHÁCH SẠN (<see cref="HotelId"/>, BR-M06-002): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>.
/// Cột theo <c>_architecture/sql-table/ReservationRoomPrice.sql</c> (chép đủ cột để MOD-06 dùng nguyên model); không khoá ngoại vật lý (A-60).
/// </summary>
public class ReservationRoomPrice : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Phòng-đơn (<see cref="ReservationRoom.Id"/>), cùng khách sạn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Khách sạn (A-10) — chép từ đơn lúc ghi, bất biến (BR-M06-002).</summary>
    public int HotelId { get; set; }

    /// <summary>Phòng (<see cref="Room.Id"/>); trống khi chưa xếp phòng. Chỉ mục <c>IX_ReservationRoomPrice_RoomId</c> phục vụ đếm tham chiếu (DC-12); hàng NULL không tính.</summary>
    public int? RoomId { get; set; }

    /// <summary>Ngày của đêm (ngày thuần, giờ 00:00:00).</summary>
    public DateTime Date { get; set; }

    /// <summary>Giá chốt của đêm (VND, số nguyên đồng 0..9.999.999.999.999).</summary>
    public decimal Price { get; set; }

    /// <summary>Đêm còn hiệu lực (true) hay bị cắt do sửa ngày / rời sớm (false).</summary>
    public bool IsEffective { get; set; } = true;

    /// <summary>Giá đã gồm thuế phí; trống = theo dịch vụ phòng-ngày (CR-14).</summary>
    public bool? IsNET { get; set; }

    /// <summary>
    /// Đêm có giá NHẬP TAY (ĐỔI 2026-12-03 theo dev — UI-06-01-14, R-06-04-17): true khi giá của đêm do người dùng nhập (tạo đơn / thêm phòng có giá tay, đêm kéo dài hoặc đêm bù lúc Check-in của
    /// phòng-đơn giá tay, sửa giá theo đêm); đổi nhóm nguồn khách / đối tác / loại phòng (R-06-04-16, -18, -20) BỎ QUA đêm này. «Tra lại bảng giá» đặt về false.
    /// Cột <c>bit NOT NULL DEFAULT 0</c> (script <c>2026-12-03_reservation-room-price-is-manual.sql</c>).
    /// </summary>
    public bool IsManual { get; set; }

    /// <summary>Trạng thái đồng bộ theo phòng-đơn cha (BR-M06-064).</summary>
    public EReservationRoomStatus Status { get; set; }

    /// <summary>Ngày tạo (AUD4, A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4, A-59) — 0 = Hệ thống.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Gói giá — cột chờ: NULL = gói giá mặc định; chưa dùng (A-237).</summary>
    public int? RatePlanId { get; set; }
}
