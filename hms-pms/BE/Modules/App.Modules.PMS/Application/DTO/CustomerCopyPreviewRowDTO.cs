namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng Xem trước sao chép (R-03-08-7…11): họ tên + số giấy tờ NGUYÊN VĂN của khách nguồn (D90), kết quả, mã khách ở đích (Đã có) hoặc khách trùng (Cảnh báo trùng).</summary>
public class CustomerCopyPreviewRowDTO
{
    /// <summary>Khách nguồn.</summary>
    public int SourceCustomerId { get; set; }

    /// <summary>Họ tên khách nguồn.</summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>Số giấy tờ khách nguồn.</summary>
    public string? IdentificationCard { get; set; }

    /// <summary>Tên quốc tịch.</summary>
    public string NationalityName { get; set; } = string.Empty;

    /// <summary>Kết quả.</summary>
    public ECustomerCopyOutcome Outcome { get; set; }

    /// <summary>Tên kết quả.</summary>
    public string OutcomeName { get; set; } = string.Empty;

    /// <summary>Mã khách ở đích (kết quả Đã có — Id nhỏ nhất).</summary>
    public int? ExistingCustomerId { get; set; }

    /// <summary>Khách trùng ở đích (kết quả Cảnh báo trùng).</summary>
    public List<CustomerDuplicateDTO> Duplicates { get; set; } = [];
}
