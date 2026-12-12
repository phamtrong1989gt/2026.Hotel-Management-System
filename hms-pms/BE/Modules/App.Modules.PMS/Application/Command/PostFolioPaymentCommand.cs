using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Ghi thanh toán / đặt cọc / hoàn tiền / công nợ đối tác (POST PostPayment; K15, F-08-03 R-08-03-1…25, M10): loại do nút bấm quyết định (<see cref="Kind"/>), phương thức là một dịch vụ <c>Nature</c> Payment cùng loại.
/// Người dùng nhập số DƯƠNG, hệ thống gán dấu vào <c>Total</c> (R-08-03-5). Chỉ điểm vào ADD — KHÔNG có thanh toán thay khách bỏ đi / thanh toán các bill còn số dư (M11, M12: đợt sau).
/// </summary>
public class PostFolioPaymentCommand
{
    /// <summary>Id đơn.</summary>
    [Required(ErrorMessage = "Vui lòng chọn đơn")]
    public int? ReservationId { get; set; }

    /// <summary>Loại giao dịch: 0 Thanh toán · 1 Đặt cọc · 2 Hoàn tiền · 3 Công nợ đối tác. Bắt buộc.</summary>
    [Required(ErrorMessage = "Vui lòng chọn loại giao dịch")]
    public byte? Kind { get; set; }

    /// <summary>Id dịch vụ phương thức (đang Sử dụng, <c>Nature</c> Payment, <c>PaymentKind</c> bằng <see cref="Kind"/>).</summary>
    [Required(ErrorMessage = "Vui lòng chọn phương thức")]
    public int? ServiceId { get; set; }

    /// <summary>Phòng-đơn của Folio đích; trống = sổ quỹ chung (R-08-03-8).</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang (bill) đích 1..CF-08.</summary>
    [Required(ErrorMessage = "Vui lòng chọn trang")]
    public int? Page { get; set; }

    /// <summary>Số tiền: số nguyên đồng dương, tối đa 9,999,999,999,999 (R-08-03-6).</summary>
    [Required(ErrorMessage = "Số tiền không thể bằng 0")]
    public decimal? Amount { get; set; }

    /// <summary>Mã tham chiếu 1..50 ký tự (bắt buộc theo cờ <c>RequirePaymentRef</c> của dịch vụ) — R-08-03-17.</summary>
    public string? PaymentRef { get; set; }

    /// <summary>Ghi chú (≤ 500).</summary>
    public string? Note { get; set; }

    /// <summary>
    /// «Trả cho phòng» (R-08-03-41, dev 2026-12-11) — phòng được tính khoản này, ĐỘC LẬP với Folio chịu ghi. Trống = theo Folio (như cũ);
    /// <c>ROOM</c> = phòng <see cref="PayForRoomId"/>; <c>DUE_ROOMS</c> = mỗi phòng còn thiếu một dòng (phần dư một dòng không gắn); <c>NONE</c> = không gắn.
    /// </summary>
    [MaxLength(12)]
    public string? PayFor { get; set; }

    /// <summary>Phòng-đơn được tính khi <see cref="PayFor"/> = <c>ROOM</c>.</summary>
    public int? PayForRoomId { get; set; }

    /// <summary>Người dùng đã xác nhận cảnh báo mềm «trùng mã tham chiếu» (R-08-03-19).</summary>
    public bool ConfirmDuplicateRef { get; set; }

    /// <summary>Ngày hệ thống người dùng thấy lúc mở hộp (R-08-03-22).</summary>
    [Required(ErrorMessage = "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại")]
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Mã chống gửi trùng (R-08-03-21).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
