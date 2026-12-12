using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Huỷ giao dịch (POST CancelTransaction; K16, F-08-04 R-08-04-4…25, M13): MỘT hoặc nhiều giao dịch hiệu lực (tối đa 200) của cùng MỘT Folio và MỘT trang; huỷ = ghi giao dịch đảo dấu, KHÔNG xoá gốc. Hành động nhạy cảm (<c>default: deny</c>).
/// Chỉ HUỶ: ghi sai thì huỷ rồi ghi mới (dev 2026-12-11 bỏ «Huỷ và ghi lại»). Mang <c>ExpectedDate</c> BẮT BUỘC (R-08-04-23).
/// </summary>
public class CancelFolioTransactionCommand
{
    /// <summary>Id đơn.</summary>
    [Required(ErrorMessage = "Vui lòng chọn đơn")]
    public int? ReservationId { get; set; }

    /// <summary>Mã các giao dịch gốc (1..200).</summary>
    public List<int>? TransactionIds { get; set; }

    /// <summary>Lý do (1..500 sau khi cắt khoảng trắng) — lưu ở <c>Note</c> của giao dịch đảo dấu (R-08-04-17).</summary>
    public string? Reason { get; set; }

    /// <summary>Cặp (mã giao dịch, <c>HasRealCash</c>) cho giao dịch tiền mặt thuộc ca đã chốt số đếm; giao dịch không có trong danh sách hiểu là <c>true</c> (R-08-04-18).</summary>
    public List<FolioRealCashFlag>? RealCash { get; set; }

    /// <summary>Ngày hệ thống người dùng thấy lúc mở hộp (R-08-04-23).</summary>
    [Required(ErrorMessage = "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại")]
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Mã chống gửi trùng (R-08-04-23).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
