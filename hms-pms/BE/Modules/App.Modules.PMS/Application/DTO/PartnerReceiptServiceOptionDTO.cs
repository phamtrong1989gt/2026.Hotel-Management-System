namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dịch vụ chọn được ở hộp lập phiếu (R-08-11-15): Payment, không tiền mặt, đang Sử dụng, cùng khách sạn.</summary>
public class PartnerReceiptServiceOptionDTO
{
    /// <summary>Mã dịch vụ.</summary>
    public int Id { get; set; }

    /// <summary>Mã chữ.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên dịch vụ.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Bắt buộc mã tham chiếu (R-08-11-20).</summary>
    public bool RequirePaymentRef { get; set; }
}
