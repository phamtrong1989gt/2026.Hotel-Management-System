using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh Ghi giảm giá toàn đơn (POST PostDiscount; F-08-02 R-08-02-42…48, M9): dịch vụ giảm giá (<c>IsDiscountTrans</c>), <c>Quantity</c> −1, <c>Price</c> = số giảm; hành động nhạy cảm (<c>default: deny</c>). Kiểu giảm là cờ BẮT BUỘC (bài học #13).</summary>
public class PostFolioDiscountCommand
{
    /// <summary>Id đơn.</summary>
    [Required(ErrorMessage = "Vui lòng chọn đơn")]
    public int? ReservationId { get; set; }

    /// <summary>Id dịch vụ giảm giá (Sử dụng, còn hiệu lực theo ngày).</summary>
    [Required(ErrorMessage = "Vui lòng chọn dịch vụ giảm giá")]
    public int? ServiceId { get; set; }

    /// <summary>Phòng phát sinh (bắt buộc khi loại dịch vụ giảm giá <c>RequireRoom</c>).</summary>
    public int? UseReservationRoomId { get; set; }

    /// <summary>Phòng-đơn của Folio chịu ghi; trống = sổ quỹ chung.</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang (bill) chịu ghi.</summary>
    [Required(ErrorMessage = "Vui lòng chọn trang")]
    public int? Page { get; set; }

    /// <summary>Kiểu giảm: <c>true</c> = theo phần trăm, <c>false</c> = theo số tiền (R-08-02-45). Bắt buộc.</summary>
    [Required(ErrorMessage = "Vui lòng chọn kiểu giảm")]
    public bool? IsPercent { get; set; }

    /// <summary>Số tiền giảm (kiểu số tiền): số nguyên đồng dương.</summary>
    public decimal? Amount { get; set; }

    /// <summary>Phần trăm giảm (kiểu phần trăm): &gt; 0 và ≤ 100, ≤ 3 chữ số thập phân.</summary>
    public decimal? Percent { get; set; }

    /// <summary>Lý do (1..500; kiểu phần trăm 1..450) — R-08-02-44.</summary>
    public string? Reason { get; set; }

    /// <summary>Ngày hệ thống người dùng thấy lúc mở hộp (R-08-02-19).</summary>
    [Required(ErrorMessage = "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại")]
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Mã chống gửi trùng (R-08-02-18).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
