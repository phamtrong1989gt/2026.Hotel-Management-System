using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Đơn đặt phòng (MOD-06 · M06-F02) — bảng DO MODULE KHÁC SỞ HỮU; ở module BookingStatus chỉ là mô hình CHỈ ĐỌC để đếm tham chiếu <c>Reservation.BookingStatusId</c> (R-01-04-11, DC-12, luật B1–B2).
/// KHÔNG có controller, dịch vụ, DTO ở đây (việc của MOD-06). Bảng vật lý do script cài đặt của MOD-06 tạo; hồ sơ tách theo khách sạn (<see cref="HotelId"/>, A-10, BR-M06-002).
/// <para>Cột theo <c>_architecture/sql-table/Reservation.sql</c> (chép đủ cột để MOD-06 dùng nguyên model); kiểu <c>tinyint</c> có enum thì dùng enum <see cref="EReservationRoomStatus"/> / <see cref="ERentalType"/> (enums.md — tên giá trị theo SRS, ◐).
/// Bảng KHÔNG có khoá ngoại vật lý (A-60).</para>
/// </summary>
public class Reservation : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — bất biến sau khi tạo (BR-M06-002).</summary>
    public int HotelId { get; set; }

    /// <summary>Mã đặt phòng <c>BK-&lt;năm&gt;-&lt;số 5 chữ số&gt;</c> — máy chủ cấp, duy nhất toàn hệ thống (DC-06, BR-M06-028).</summary>
    [MaxLength(20)]
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Trạng thái đơn — hàm của các phòng-đơn (BR-M06-004, INV-11); KHÔNG phải cờ sử dụng.</summary>
    public EReservationRoomStatus Status { get; set; } = EReservationRoomStatus.Booked;

    /// <summary>Đối tác (MOD-03), cùng <see cref="HotelId"/> (INV-37).</summary>
    public int PartnerId { get; set; }

    /// <summary>Nhóm nguồn khách (MOD-03), cùng <see cref="HotelId"/> (INV-37).</summary>
    public int PartnerGroupId { get; set; }

    /// <summary>Hình thức thanh toán dự kiến (MOD-01), nhãn tham khảo (BR-M06-033); NULL = chưa có.</summary>
    public int? PaymentId { get; set; }

    /// <summary>Nguồn đặt phòng (MOD-01 — <see cref="BookingStatus.Id"/>), nhãn tham khảo, không phải trạng thái đơn (BR-M06-033); không khoá ngoại. Cột được đếm bởi hàm tham chiếu DC-12 (chỉ mục <c>IX_Reservation_BookingStatusId</c>); hàng NULL không tính.</summary>
    public int? BookingStatusId { get; set; }

    /// <summary>Khách người đặt (MOD-03), cùng <see cref="HotelId"/> (INV-37).</summary>
    public int? OrdererCustomerId { get; set; }

    /// <summary>Họ tên người đặt — bị ghi đè bằng hằng "ĐÃ ẨN DANH" khi nhận EV-24 (BR-M06-105).</summary>
    [MaxLength(100)]
    public string OrdererFullName { get; set; } = string.Empty;

    /// <summary>Điện thoại người đặt — lưu nguyên văn (BR-M06-185, BR-M06-186).</summary>
    [MaxLength(20)]
    public string? OrdererPhone { get; set; }

    /// <summary>Email người đặt.</summary>
    [MaxLength(100)]
    public string? OrdererEmail { get; set; }

    /// <summary>true = khách đoàn.</summary>
    public bool IsVisitors { get; set; }

    /// <summary>Tên đoàn hoặc sự kiện.</summary>
    [MaxLength(100)]
    public string? BookingName { get; set; }

    /// <summary>Màu hiển thị lịch (không phải dữ liệu nghiệp vụ).</summary>
    [MaxLength(20)]
    public string? ColorVisitors { get; set; }

    /// <summary>Mã đặt phòng bên ngoài / ChannelOrderCode (BR-M06-170, BR-M06-171); rỗng thì lưu NULL.</summary>
    [MaxLength(100)]
    public string? OnlineCode { get; set; }

    /// <summary>Hình thức thuê (ngày / giờ) — BR-M06-021, BR-M06-120.</summary>
    public ERentalType RentalType { get; set; }

    /// <summary>true = mọi ghi tiền của đơn điền sẵn sổ quỹ chung (DC-17, BR-M06-116).</summary>
    public bool AutoMoveToMain { get; set; }

    /// <summary>Tạm giữ phòng (D93, BR-M06-227).</summary>
    public bool IsHold { get; set; }

    /// <summary>Hạn nhắc quá hạn của đơn tạm giữ (giờ UTC+7); chỉ có nghĩa khi <see cref="IsHold"/> (BR-M06-227).</summary>
    public DateTime? HoldUntil { get; set; }

    /// <summary>Có bữa sáng của đơn (BR-M06-029) ◐.</summary>
    public bool IsBreakfast { get; set; }

    /// <summary>Ghi chú.</summary>
    [MaxLength(2000)]
    public string? Note { get; set; }

    /// <summary>Ngày tạo (AUD4, A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4) — 0 = Hệ thống (A-59).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa — cũng là mốc chống sửa đồng thời (BR-M06-206).</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa.</summary>
    public int? UpdatedUser { get; set; }
}

/// <summary>Trạng thái đơn / phòng-đơn (<c>tinyint</c>; MOD-06, BR-M06-003, SM-01; tên hiển thị tiếng Anh chuẩn khách sạn — dev 2026-12-11; giá trị mới chỉ thêm ở cuối, không đổi số — CR-02).</summary>
public enum EReservationRoomStatus : byte
{
    /// <summary>Khách không đến.</summary>
    [Display(Name = "No-show")]
    NoShow = 0,

    /// <summary>Đã đặt.</summary>
    [Display(Name = "Booked")]
    Booked = 1,

    /// <summary>Hủy phòng.</summary>
    [Display(Name = "Cancelled")]
    Cancel = 2,

    /// <summary>Khách đã Check-in.</summary>
    [Display(Name = "In-house")]
    Checkin = 3,

    /// <summary>Khách đã Check-out.</summary>
    [Display(Name = "Checked out")]
    Checkout = 4,
}

/// <summary>Hình thức thuê phòng (<c>tinyint</c>; MOD-06, BR-M06-021, BR-M06-026, enums.md ◐; giá trị mới chỉ thêm ở cuối — CR-02).</summary>
public enum ERentalType : byte
{
    /// <summary>Thuê theo ngày.</summary>
    [Display(Name = "Theo ngày")]
    Day = 0,

    /// <summary>Thuê theo giờ.</summary>
    [Display(Name = "Theo giờ")]
    Hour = 1,
}
