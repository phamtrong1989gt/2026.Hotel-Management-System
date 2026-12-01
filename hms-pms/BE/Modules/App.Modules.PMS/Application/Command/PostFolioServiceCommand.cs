using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Thêm giao dịch dịch vụ (POST PostService; K13, F-08-02 R-08-02-1…25, M5): dịch vụ thường (<c>BillType</c> 0: <see cref="Quantity"/> + <see cref="Price"/>) hoặc bán theo sản phẩm (<c>BillType</c> 1: <see cref="Products"/>).
/// Người dùng luôn nhập số DƯƠNG (R-08-02-16). Mang <c>ExpectedDate</c> BẮT BUỘC (R-08-02-19) và <c>RequestId</c> (R-08-02-18). KHÔNG mang <c>PaymentRef</c> (dịch vụ doanh thu không có — R-08-02-22).
/// </summary>
public class PostFolioServiceCommand
{
    /// <summary>Id đơn.</summary>
    [Required(ErrorMessage = "Vui lòng chọn đơn")]
    public int? ReservationId { get; set; }

    /// <summary>Id dịch vụ (Revenue, Sử dụng; không phải mã gán đặc biệt — R-08-02-5).</summary>
    [Required(ErrorMessage = "Vui lòng chọn dịch vụ")]
    public int? ServiceId { get; set; }

    /// <summary>Phòng-đơn phát sinh (bắt buộc khi loại dịch vụ <c>RequireRoom</c>).</summary>
    public int? UseReservationRoomId { get; set; }

    /// <summary>Phòng-đơn của Folio chịu ghi; trống = sổ quỹ chung (R-08-02-9).</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang (bill) đích 1..CF-08.</summary>
    [Required(ErrorMessage = "Vui lòng chọn trang")]
    public int? Page { get; set; }

    /// <summary>Số lượng của dịch vụ <c>BillType</c> 0 (&gt; 0, ≤ CF-43, ≤ 3 chữ số lẻ).</summary>
    public decimal? Quantity { get; set; }

    /// <summary>Giá nhập tay (chỉ khi <c>IsAllowEditPrice</c>; trống = giá niêm yết) — R-08-02-10.</summary>
    public decimal? Price { get; set; }

    /// <summary>Lý do khi giá khác giá niêm yết (1..500).</summary>
    public string? PriceReason { get; set; }

    /// <summary>Chiết khấu theo phần trăm 0..100 (không nhập đồng thời với <see cref="DiscountPrice"/>) — R-08-02-11.</summary>
    public decimal? DiscountRate { get; set; }

    /// <summary>Chiết khấu theo số tiền (cho cả dòng).</summary>
    public decimal? DiscountPrice { get; set; }

    /// <summary>Ghi chú (≤ 500).</summary>
    public string? Note { get; set; }

    /// <summary>Các dòng sản phẩm của dịch vụ <c>BillType</c> 1.</summary>
    public List<FolioProductLine>? Products { get; set; }

    /// <summary>Ngày hệ thống người dùng thấy lúc mở hộp (R-08-02-19).</summary>
    [Required(ErrorMessage = "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại")]
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Mã chống gửi trùng (R-08-02-18).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
