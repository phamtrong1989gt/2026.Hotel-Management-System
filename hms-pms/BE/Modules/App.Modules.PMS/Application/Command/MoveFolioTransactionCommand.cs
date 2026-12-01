using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Chuyển trang / Chuyển Folio (POST MoveTransaction; K17, F-08-05 R-08-05-1…26, M15 / M16): đổi ĐÚNG hai cột <c>Page</c> và <c>FolioReservationRoomId</c> của 1..200 giao dịch hiệu lực của cùng MỘT Folio và MỘT trang (gồm các dòng điều chỉnh đi kèm);
/// KHÔNG đổi số tiền, ca, ngày. Nguyên tử: một giao dịch vướng ⇒ từ chối CẢ lệnh. Hành động nhạy cảm (<c>default: deny</c>). Mang <c>ExpectedDate</c> BẮT BUỘC (R-08-05-17) và <c>RequestId</c> (R-08-05-18).
/// </summary>
public class MoveFolioTransactionCommand
{
    /// <summary>Id đơn.</summary>
    [Required(ErrorMessage = "Vui lòng chọn đơn")]
    public int? ReservationId { get; set; }

    /// <summary>Mã các giao dịch cần chuyển (1..200; gồm cả dòng điều chỉnh đi kèm giao dịch gốc — R-08-05-13).</summary>
    public List<int>? TransactionIds { get; set; }

    /// <summary>Kiểu chuyển: <c>page</c> (đổi trang trong cùng Folio) hoặc <c>folio</c> (sang Folio khác, kèm trang đích). Bắt buộc — không có mặc định ngầm (bài học #13).</summary>
    [Required(ErrorMessage = "Vui lòng chọn kiểu chuyển")]
    public string? Mode { get; set; }

    /// <summary>Trang đích 1..CF-08 (bắt buộc khi <c>page</c>; khi <c>folio</c> trống = giữ trang hiện tại — R-08-05-7).</summary>
    public int? TargetPage { get; set; }

    /// <summary>Folio đích khi <c>folio</c>: 0 = sổ quỹ chung (MAIN), còn lại = Id phòng-đơn của CÙNG đơn (R-08-05-7).</summary>
    public int? TargetFolioKey { get; set; }

    /// <summary>Folio NGUỒN người dùng thấy lúc mở hộp (0 = MAIN) — lệch với giao dịch thật ⇒ <c>ERR-STATE</c> (R-08-05-19). Trống = không kiểm.</summary>
    public int? ExpectedFolioKey { get; set; }

    /// <summary>Trang NGUỒN người dùng thấy lúc mở hộp — lệch ⇒ <c>ERR-STATE</c> (R-08-05-19). Trống = không kiểm.</summary>
    public int? ExpectedPage { get; set; }

    /// <summary>Ghi chú tuỳ chọn (≤ 500) — chỉ vào nhật ký (R-08-05-16).</summary>
    public string? Note { get; set; }

    /// <summary>Ngày hệ thống người dùng thấy lúc mở hộp (R-08-05-17).</summary>
    [Required(ErrorMessage = "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại")]
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Mã chống gửi trùng (R-08-05-18).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
