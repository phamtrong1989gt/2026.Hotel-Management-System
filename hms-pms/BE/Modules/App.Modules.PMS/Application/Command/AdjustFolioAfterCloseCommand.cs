using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Điều chỉnh sau Check-out / sau đóng ngày (POST Adjust; F-08-08 K19 <c>AdjustTransaction</c>, M21 / M22 / M23): <see cref="Preview"/> true ⇒ kiểm điều kiện mở (R-08-08-3), tính từng dòng bằng hàm thuế phí duy nhất, tổng S theo bill
/// và số dư sau điều chỉnh, gợi ý bill mặc định — KHÔNG ghi, KHÔNG khoá; false ⇒ MỘT giao dịch TX-05 ghi mọi dòng (PostMode 1, sổ quỹ chung, ngày hệ thống HIỆN TẠI) + dòng cân, mỗi bill bị chạm về 0 (R-08-08-2, 16, 27).
/// </summary>
public class AdjustFolioAfterCloseCommand
{
    /// <summary>true = xem trước, false = ghi — nullable + [Required] (bài học #13).</summary>
    [Required(ErrorMessage = "Thiếu chế độ xem trước / ghi")]
    public bool? Preview { get; set; }

    /// <summary>Id đơn.</summary>
    [Required(ErrorMessage = "Vui lòng chọn đơn")]
    public int? ReservationId { get; set; }

    /// <summary>Bill điều chỉnh mặc định (trang của sổ quỹ chung); trống ⇒ máy chủ chọn theo R-08-08-15.</summary>
    public int? Page { get; set; }

    /// <summary>Các dòng điều chỉnh / bổ sung / đảo dấu.</summary>
    public List<FolioAdjustLine>? Lines { get; set; }

    /// <summary>Các dòng cân.</summary>
    public List<FolioAdjustBalanceLine>? Balances { get; set; }

    /// <summary>Lý do (BẮT BUỘC khi ghi; 1..500 — R-08-08-19).</summary>
    public string? Reason { get; set; }

    /// <summary>Ngày hệ thống lúc mở màn (BẮT BUỘC — R-08-08-26).</summary>
    [Required(ErrorMessage = "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại")]
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Mã chống gửi trùng (bắt buộc khi ghi; xem trước có thể trống).</summary>
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string? RequestId { get; set; }
}
