using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một nguồn tra cứu mã số thuế trả về màn cấu hình. KHÔNG bao giờ mang giá trị header.</summary>
public class EInvoiceTaxLookupSourceDTO
{
    public int Id { get; set; }
    public int SortOrder { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public EInvoiceTaxLookupMethod Method { get; set; }
    public string Url { get; set; } = string.Empty;
    public string? Body { get; set; }
    public int TimeoutSeconds { get; set; }

    /// <summary>Tên các khoá đã lưu (chỉ GetById / sau khi lưu; danh sách để trống).</summary>
    public List<EInvoiceTaxLookupHeaderDTO> HeaderNames { get; set; } = [];

    /// <summary>Khoá đã lưu không giải mã được (khoá mã hoá của hệ thống đổi) — phải nhập lại.</summary>
    public bool HeadersUnreadable { get; set; }

    public string? SuccessPath { get; set; }
    public string? SuccessValue { get; set; }
    public string NamePath { get; set; } = string.Empty;
    public string AddressPath { get; set; } = string.Empty;
    public string? StatusPath { get; set; }
    public string? EmailPath { get; set; }
    public bool? LastTestOk { get; set; }
    public DateTime? LastTestAt { get; set; }

    /// <summary>Mốc khoá lạc quan khi Sửa.</summary>
    public DateTime ExpectedUpdatedDate { get; set; }
}
