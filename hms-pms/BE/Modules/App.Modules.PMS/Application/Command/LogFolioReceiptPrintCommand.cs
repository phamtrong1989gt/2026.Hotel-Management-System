using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh ghi nhận lần IN Phiếu thanh toán (POST ReceiptPrint; F-08-07 R-08-07-14, 15): MỘT dòng nhật ký <c>adm.Log</c>, KHÔNG ghi sổ cái, KHÔNG <c>ExpectedDate</c>, KHÔNG khoá <c>TimeSystem</c>. Không mang dữ liệu cá nhân.</summary>
public class LogFolioReceiptPrintCommand
{
    /// <summary>Id đơn.</summary>
    [Required(ErrorMessage = "Vui lòng chọn đơn")]
    public int? ReservationId { get; set; }

    /// <summary>Folio đã in: 0 = sổ quỹ chung (MAIN), còn lại = Id phòng-đơn.</summary>
    [Required(ErrorMessage = "Hãy chọn Folio")]
    public int? FolioKey { get; set; }

    /// <summary>Trang đã in; trống = «Tất cả trang».</summary>
    public int? Page { get; set; }
}
