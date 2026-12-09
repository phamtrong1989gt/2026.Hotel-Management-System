using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// CMD-01 chế độ THEO PHÒNG (<c>AllocationMode</c> = 1) — lệnh K02 «Tạo đơn kéo thả cho khách vãng lai» (F-05-04 R-05-04-21; MOD-06 là nguồn cuối cùng của danh sách tham số).
/// ĐỔI 2026-12-08 theo dev (hộp tạo đơn giống «Thêm mới»): thêm <c>PartnerGroupId</c>, <c>OrdererCustomerId</c>, <c>IsVisitors</c>, <c>IsHold</c> / <c>HoldUntil</c>, đặt cọc và giá trị theo TỪNG PHÒNG
/// (<see cref="Rooms"/>); các trường này đi vào CÙNG luật tạo đơn K01. CỐ Ý KHÔNG có <c>AutoMoveToMain</c>, <c>ManualPrices</c> — R-05-04-20, 21.
/// <c>HotelId</c> suy từ vai trò (A-83).
/// </summary>
public class CreateReservationByRoomCommand
{
    /// <summary>Đối tác (bắt buộc; cùng khách sạn — R-05-04-9, 10).</summary>
    public int? PartnerId { get; set; }

    /// <summary>Nhóm đối tác (khoá bảng giá) đã chọn; trống = nhóm của đối tác. Đối tác phải thuộc nhóm — luật K01 (R-05-04-9).</summary>
    public int? PartnerGroupId { get; set; }

    /// <summary>Hình thức thanh toán (bắt buộc, đang Sử dụng — R-05-04-11).</summary>
    public int? PaymentId { get; set; }

    /// <summary>Nguồn đặt phòng (không bắt buộc — R-05-04-11).</summary>
    public int? BookingStatusId { get; set; }

    /// <summary>Hồ sơ khách gắn làm người đặt (không bắt buộc; cùng khách sạn, chưa ẩn danh — luật K01; R-05-04-40).</summary>
    public int? OrdererCustomerId { get; set; }

    /// <summary>Họ tên người đặt (bắt buộc, ≤ 100 — R-05-04-12).</summary>
    [MaxLength(100, ErrorMessage = "Họ tên người đặt tối đa 100 ký tự.")]
    public string? OrdererFullName { get; set; }

    /// <summary>Điện thoại người đặt (≤ 20; điện thoại hoặc email — R-05-04-13).</summary>
    [MaxLength(20, ErrorMessage = "Điện thoại tối đa 20 ký tự.")]
    public string? OrdererPhone { get; set; }

    /// <summary>Email người đặt (≤ 100).</summary>
    [MaxLength(100, ErrorMessage = "Email tối đa 100 ký tự.")]
    public string? OrdererEmail { get; set; }

    /// <summary>Tên đoàn (≤ 100).</summary>
    [MaxLength(100, ErrorMessage = "Tên đoàn tối đa 100 ký tự.")]
    public string? BookingName { get; set; }

    /// <summary>Khách đoàn (R-05-04-17).</summary>
    public bool IsVisitors { get; set; }

    /// <summary>Màu thanh đơn: một trong tám màu <c>#RRGGBB</c> hoặc trống (R-05-04-18).</summary>
    [MaxLength(7, ErrorMessage = "Màu phải dạng #RRGGBB.")]
    public string? ColorVisitors { get; set; }

    /// <summary>Mã đặt phòng trực tuyến (≤ 100 — R-05-04-30).</summary>
    [MaxLength(100, ErrorMessage = "Mã trực tuyến tối đa 100 ký tự.")]
    public string? OnlineCode { get; set; }

    /// <summary>Loại thuê (bắt buộc — R-05-04-14).</summary>
    public ERentalType? RentalType { get; set; }

    /// <summary>Ngày giờ nhận (bắt buộc, ngày ≥ D).</summary>
    public DateTime? CheckInTime { get; set; }

    /// <summary>Ngày giờ trả (bắt buộc, sau giờ nhận).</summary>
    public DateTime? CheckOutTime { get; set; }

    /// <summary>Các phòng đã chọn (1 … CF-10, cùng khoảng ngày — R-05-04-7). Trần cứng 100 Id ở lớp nhận lệnh (CF-10 kiểm tiếp ở dịch vụ TRƯỚC khi đọc / khoá — review #29).</summary>
    [MaxLength(100, ErrorMessage = "Mỗi lần tạo tối đa 100 phòng.")]
    public List<int> RoomIds { get; set; } = [];

    /// <summary>Người lớn mỗi phòng (0–100; trống = <c>RoomType.GuestNumber</c> của phòng — R-05-04-16).</summary>
    [Range(0, 100, ErrorMessage = "Số người lớn từ 0 đến 100.")]
    public int? Adults { get; set; }

    /// <summary>
    /// Số khách và giá thủ công theo TỪNG PHÒNG (ĐỔI 2026-12-08 — R-05-04-16, 19): phòng có mục dùng đúng mục đó, phòng không có mục dùng <see cref="Adults"/> / <see cref="UseManualPrice"/> chung.
    /// Mục trỏ phòng ngoài <see cref="RoomIds"/> hoặc trùng phòng ⇒ từ chối trước mọi khoá / ghi.
    /// </summary>
    [MaxLength(100, ErrorMessage = "Mỗi lần tạo tối đa 100 phòng.")]
    public List<CreateReservationByRoomLine>? Rooms { get; set; }

    /// <summary>Trẻ em mỗi phòng (0–100).</summary>
    [Range(0, 100, ErrorMessage = "Số trẻ em từ 0 đến 100.")]
    public int? Childrens { get; set; }

    /// <summary>Em bé mỗi phòng (0–100).</summary>
    [Range(0, 100, ErrorMessage = "Số em bé từ 0 đến 100.")]
    public int? Babies { get; set; }

    /// <summary>Ăn sáng (mặc định false).</summary>
    public bool IsBreakfast { get; set; }

    /// <summary>Tạm giữ phòng (chỉ nhắc quá hạn — R-05-04-39).</summary>
    public bool IsHold { get; set; }

    /// <summary>Giữ phòng đến (không được ở quá khứ — luật K01).</summary>
    public DateTime? HoldUntil { get; set; }

    /// <summary>Số tiền đặt cọc (trống / 0 = không cọc). Có tiền ⇒ người gọi PHẢI giữ thêm quyền <c>Reservation/Create</c> (R-05-04-38); luật tiền, ca và giao dịch như K01.</summary>
    public decimal? DepositAmount { get; set; }

    /// <summary>Phương thức cọc (dịch vụ thanh toán của khách sạn).</summary>
    public int? DepositServiceId { get; set; }

    /// <summary>Mã tham chiếu của giao dịch cọc (bắt buộc khi phương thức đòi mã).</summary>
    [MaxLength(50, ErrorMessage = "Mã tham chiếu tối đa 50 ký tự")]
    public string? DepositPaymentRef { get; set; }

    /// <summary>Ghi chú (≤ 2000).</summary>
    [MaxLength(2000, ErrorMessage = "Ghi chú tối đa 2000 ký tự.")]
    public string? Note { get; set; }

    /// <summary>Bật giá thủ công (chỉ thuê ngày — R-05-04-19).</summary>
    public bool UseManualPrice { get; set; }

    /// <summary>MỘT giá (đã gồm thuế phí) cho mọi đêm của mọi phòng (0 … 9 999 999 999 999 — DC-11).</summary>
    public decimal? ManualPrice { get; set; }

    /// <summary>Lý do giá thủ công (bắt buộc khi bật, ≤ 500).</summary>
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự.")]
    public string? ManualPriceReason { get; set; }

    /// <summary>Mã ý định thao tác (DC-08; giữ khi bấm lại / gửi lại — R-05-04-26).</summary>
    public string RequestId { get; set; } = string.Empty;
}
