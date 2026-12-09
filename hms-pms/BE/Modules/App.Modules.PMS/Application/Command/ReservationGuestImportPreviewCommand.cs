using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application.DTO;

namespace App.Modules.PMS.Application.Command;

/// <summary>Truy vấn XEM TRƯỚC tệp nhập khách đã tải lên (M06-F13-PREVIEW, R-06-13-9): không ghi; phân trang 100 dòng (R-06-13-29); lọc theo mức.</summary>
public class ReservationGuestImportPreviewCommand
{
    /// <summary>Đơn đặt phòng.</summary>
    public int ReservationId { get; set; }

    /// <summary>Khoá tệp tạm do lệnh tải lên trả.</summary>
    [Required(ErrorMessage = "Chưa tải tệp lên")]
    [MaxLength(64, ErrorMessage = "Khoá tệp không hợp lệ")]
    public string FileKey { get; set; } = string.Empty;

    /// <summary>Trang (từ 1).</summary>
    public int PageIndex { get; set; } = 1;

    /// <summary>Lọc theo mức (trống = Tất cả).</summary>
    public EReservationBatchRowLevel? Level { get; set; }
}
