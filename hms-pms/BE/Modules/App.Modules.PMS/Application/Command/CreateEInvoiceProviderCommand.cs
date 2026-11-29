namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh thêm cấu hình nhà cung cấp (POST CreateEInvoiceProvider; R-09-04-12, -41). Không <c>IsActive</c> / <c>EffectiveTo</c>: dòng mới luôn mở và bật.
/// </summary>
public class CreateEInvoiceProviderCommand : EInvoiceProviderCommandBase
{
    /// <summary>Id dòng mở người dùng đã xác nhận đóng (R-09-04-12); trống ở lần gửi đầu. Khác dòng mở hiện tại ⇒ ERR-STATE.</summary>
    public int? ConfirmCloseConfigId { get; set; }
}
