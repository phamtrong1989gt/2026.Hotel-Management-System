using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tạo đơn theo loại phòng (POST CreateReservation; K01 <c>Create</c>, F-06-02 R-06-02-1…35). <c>HotelId</c>, <c>BookingReference</c>, <c>Status</c>, bốn cột kiểm toán KHÔNG có (máy chủ gán). KHÔNG có thanh toán / đặt cọc (A-104).
/// Mọi kiểm nghiệp vụ do dịch vụ làm để lệnh sai nhận đúng một câu; <see cref="RequestId"/> sinh MỘT lần mỗi ý định (R-06-02-16).
/// </summary>
public class CreateReservationCommand
{
    /// <summary>Đối tác (cùng khách sạn).</summary>
    public int? PartnerId { get; set; }

    /// <summary>Nhóm nguồn khách áp giá; trống = nhóm của đối tác.</summary>
    public int? PartnerGroupId { get; set; }

    /// <summary>Hình thức thanh toán dự kiến (đang Sử dụng; nhãn tham khảo).</summary>
    public int? PaymentId { get; set; }

    /// <summary>Nguồn đặt phòng (đang Sử dụng; không bắt buộc).</summary>
    public int? BookingStatusId { get; set; }

    /// <summary>Hồ sơ khách của người đặt (liên kết CRM tuỳ chọn).</summary>
    public int? OrdererCustomerId { get; set; }

    /// <summary>Họ tên người đặt (bản chụp, ≤ 100).</summary>
    public string? OrdererFullName { get; set; }

    /// <summary>Điện thoại người đặt (≤ 20; R-06-02-19).</summary>
    public string? OrdererPhone { get; set; }

    /// <summary>Email người đặt (≤ 100; R-06-02-19).</summary>
    public string? OrdererEmail { get; set; }

    /// <summary>Khách đoàn.</summary>
    public bool IsVisitors { get; set; }

    /// <summary>Tên đặt phòng (≤ 100).</summary>
    [MaxLength(100, ErrorMessage = "Tối đa 100 ký tự")]
    public string? BookingName { get; set; }

    /// <summary>Màu khách đoàn (≤ 20).</summary>
    [MaxLength(20, ErrorMessage = "Tối đa 20 ký tự")]
    public string? ColorVisitors { get; set; }

    /// <summary>Mã đặt phòng bên ngoài (≤ 100; R-06-02-28).</summary>
    public string? OnlineCode { get; set; }

    /// <summary>Hình thức thuê (bắt buộc).</summary>
    public ERentalType? RentalType { get; set; }

    /// <summary>Ngày giờ nhận mặc định của đơn.</summary>
    public DateTime? CheckInTime { get; set; }

    /// <summary>Ngày giờ trả mặc định của đơn.</summary>
    public DateTime? CheckOutTime { get; set; }

    /// <summary>Tự động chuyển qua FOLIO Main.</summary>
    public bool AutoMoveToMain { get; set; }

    /// <summary>Tạm giữ phòng (chỉ bật được lúc tạo, R-06-02-24).</summary>
    public bool IsHold { get; set; }

    /// <summary>Hạn nhắc của đơn tạm giữ (UTC+7); máy chủ đặt trống khi <see cref="IsHold"/> false.</summary>
    public DateTime? HoldUntil { get; set; }

    /// <summary>Có bữa sáng (sao sang phòng-đơn).</summary>
    public bool IsBreakfast { get; set; }

    /// <summary>Ghi chú (≤ 2000).</summary>
    [MaxLength(2000, ErrorMessage = "Tối đa 2000 ký tự")]
    public string? Note { get; set; }

    /// <summary>Các dòng loại phòng (tổng <c>Count</c> từ 1).</summary>
    public List<CreateReservationRoomLine>? Lines { get; set; }

    /// <summary>Mã ý định thao tác (DC-08), 1…64 ký tự.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
