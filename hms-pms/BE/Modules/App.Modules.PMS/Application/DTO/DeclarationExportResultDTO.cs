namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả Xác nhận xuất (M6 — R-07-02-19): các lô đã tạo + hồ sơ bị loại (mã + lý do); lưu theo <c>RequestId</c> (R-07-02-20).</summary>
public class DeclarationExportResultDTO : ICommandRequestResult
{
    /// <summary>Các lô đã tạo theo thứ tự.</summary>
    public List<DeclarationExportBatchDTO> Batches { get; set; } = [];

    /// <summary>Hồ sơ bị loại trước khi vào lô.</summary>
    public List<DeclarationRowResultDTO> Excluded { get; set; } = [];

    /// <summary>Kết quả trả lại cho lần gửi trùng.</summary>
    public bool IsDuplicate { get; set; }

    /// <summary>«OK» | «ERR-DUP».</summary>
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;
}
