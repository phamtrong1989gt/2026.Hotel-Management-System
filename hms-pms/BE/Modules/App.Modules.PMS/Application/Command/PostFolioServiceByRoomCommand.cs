using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh «Ghi dịch vụ theo số phòng» (POST PostServiceByRoom; M7 — F-08-02 R-08-02-31…35, K13): <see cref="Preview"/> true ⇒ chỉ kiểm từng dòng (Hợp lệ / Chặn kèm mã, Folio và trang đã điền, số tiền) KHÔNG ghi, KHÔNG khoá;
/// false ⇒ lô <c>GHI_DICH_VU_THEO_SO_PHONG</c>, mỗi dòng một CMD-02 trong TX-05 riêng (partial-commit). Giá là giá niêm yết, không chiết khấu (R-08-02-35).
/// </summary>
public class PostFolioServiceByRoomCommand
{
    /// <summary>true = xem trước (không ghi), false = ghi — nullable + [Required] để client bỏ trường không lặng lẽ thành «ghi» (bài học #13).</summary>
    [Required(ErrorMessage = "Thiếu chế độ xem trước / ghi")]
    public bool? Preview { get; set; }

    /// <summary>Phạm vi một đơn (mở từ màn Folio): chỉ tìm phòng-đơn Checkin trong đơn này; lô vượt CF-10 dòng ⇒ ERR-LIMIT.</summary>
    public int? ReservationId { get; set; }

    /// <summary>Trang mặc định của các dòng (trống = 1).</summary>
    public int? Page { get; set; }

    /// <summary>Các dòng nhập (≥ 1, ≤ 1000).</summary>
    public List<FolioServiceByRoomLine>? Lines { get; set; }

    /// <summary>Thử lại dòng Lỗi / tiếp tục sau ERR-DAY của lô có mã gốc này.</summary>
    [MaxLength(48)]
    public string? RetryOfRequestId { get; set; }

    /// <summary>Ngày hệ thống lúc mở hộp (BẮT BUỘC).</summary>
    [Required(ErrorMessage = "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại")]
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Mã chống lặp của lô (≤ 48, không «#»; xem trước có thể để trống).</summary>
    [MaxLength(48, ErrorMessage = "Mã yêu cầu của lô tối đa 48 ký tự")]
    public string? RequestId { get; set; }
}
