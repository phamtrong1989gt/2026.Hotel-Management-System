namespace App.Modules.PMS.Application.DTO;

/// <summary>Hộp xác nhận đóng dòng cũ (R-09-04-12, -14). Xác nhận = gửi lại lệnh kèm <c>ConfirmCloseConfigId</c> = <see cref="OpenConfigId"/>.</summary>
public class EInvoiceCloseConfirmDTO
{
    /// <summary>Dòng mở sẽ đóng.</summary>
    public int OpenConfigId { get; set; }

    /// <summary>Nhà cung cấp của dòng mở.</summary>
    public string OpenProviderCode { get; set; } = string.Empty;

    /// <summary>Mốc đóng (= Hiệu lực từ của dòng mới).</summary>
    public DateTime CloseAt { get; set; }

    /// <summary>Câu xác nhận.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Tổng hoá đơn đã ký chưa phát hành (chỉ khi đổi nhà cung cấp; 0 = không cảnh báo).</summary>
    public int UnissuedTotal { get; set; }

    /// <summary>Tối đa 20 mã hoá đơn.</summary>
    public List<int> UnissuedInvoiceIds { get; set; } = [];

    /// <summary>Câu cảnh báo; null khi không có.</summary>
    public string? Warning { get; set; }
}
