namespace App.Modules.PMS.Application.DTO;

/// <summary>Thiết lập hiện hành của khách sạn đang mở + mặc định (R-09-04-27).</summary>
public class EInvoiceSettingDTO : EInvoiceSettingValuesDTO
{
    /// <summary>Chưa có dòng — đang dùng mặc định.</summary>
    public bool IsDefault { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Giá trị mặc định.</summary>
    public EInvoiceSettingValuesDTO Defaults { get; set; } = new();
}
