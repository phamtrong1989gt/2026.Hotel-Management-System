namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả lưu thiết lập: <see cref="ResultCode"/> ∈ «OK» · «ERR-DUP» · «ERR-BUSY» · mã từ chối.</summary>
public class EInvoiceSettingSaveResultDTO : ICommandRequestResult
{
    /// <summary>Thiết lập sau khi ghi.</summary>
    public EInvoiceSettingDTO? Item { get; set; }

    /// <summary>Kết quả cũ của cùng <c>RequestId</c>.</summary>
    public bool IsDuplicate { get; set; }

    /// <summary>Mã kết quả.</summary>
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;
}
