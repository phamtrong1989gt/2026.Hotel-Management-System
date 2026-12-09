namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả Kiểm tra (R-09-01-40).</summary>
public class EInvoiceValidationDTO : ICommandRequestResult
{
    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = string.Empty;

    /// <summary>Vướng.</summary>
    public List<EInvoiceIssueDTO> Issues { get; set; } = [];

    /// <summary>Có vướng Chặn.</summary>
    public bool HasBlock { get; set; }

    /// <summary>Đã xoá cờ Cần kiểm lại.</summary>
    public bool RecheckCleared { get; set; }
}
