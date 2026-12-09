namespace App.Modules.PMS.Application.DTO;

/// <summary>Một người mua để chọn (VW-09 — cột cố định theo R-09-01-37: KHÔNG số giấy tờ / điện thoại / ngày sinh).</summary>
public class EInvoiceBuyerOptionDTO
{
    /// <summary>Mã đối tác / khách.</summary>
    public int Id { get; set; }

    /// <summary>Tên.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Mã số thuế (đối tác).</summary>
    public string? TaxCode { get; set; }

    /// <summary>Địa chỉ.</summary>
    public string? Address { get; set; }

    /// <summary>Email.</summary>
    public string? Email { get; set; }

    /// <summary>Đối tác «Khách lẻ».</summary>
    public bool IsDefault { get; set; }

    /// <summary>Khách đang gán cho phòng-đơn của các đơn đã chọn.</summary>
    public bool IsAssigned { get; set; }
}
