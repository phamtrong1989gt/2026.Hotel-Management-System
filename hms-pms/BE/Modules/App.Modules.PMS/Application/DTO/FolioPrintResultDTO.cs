namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả ghi nhận lần in Phiếu thanh toán (R-08-07-14): <see cref="Logged"/> true ⇒ giao diện mới mở hộp in của trình duyệt.</summary>
public class FolioPrintResultDTO
{
    /// <summary>Đã ghi MỘT dòng nhật ký của lần in.</summary>
    public bool Logged { get; set; }
}
