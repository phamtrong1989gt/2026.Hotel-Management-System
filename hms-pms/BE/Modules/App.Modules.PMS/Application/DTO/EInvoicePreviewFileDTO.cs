namespace App.Modules.PMS.Application.DTO;

/// <summary>File xem trước nháp — CHỈ trong bộ nhớ, không lưu, không ghi nhật ký (R-09-01-50).</summary>
public class EInvoicePreviewFileDTO
{
    /// <summary>Nội dung PDF.</summary>
    public byte[] Content { get; set; } = [];

    /// <summary>Tên file gợi ý.</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>Vướng Chặn (khi không gọi nhà cung cấp).</summary>
    public List<EInvoiceIssueDTO> Issues { get; set; } = [];
}
