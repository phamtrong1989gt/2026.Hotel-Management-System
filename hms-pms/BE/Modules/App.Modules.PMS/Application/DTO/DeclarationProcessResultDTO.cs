namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả lệnh Xác nhận / Báo lỗi / Thử lại / Khai báo lại (M11 — R-07-03-18): mỗi hồ sơ một dòng; lưu theo <c>RequestId</c> (R-07-03-19).</summary>
public class DeclarationProcessResultDTO : ICommandRequestResult
{
    /// <summary>Kết quả từng hồ sơ theo thứ tự gửi.</summary>
    public List<DeclarationRowResultDTO> Rows { get; set; } = [];

    /// <summary>Số hồ sơ đã xử lý.</summary>
    public int ProcessedCount { get; set; }

    /// <summary>Kết quả trả lại cho lần gửi trùng.</summary>
    public bool IsDuplicate { get; set; }

    /// <summary>«OK» | «ERR-DUP» | «ERR-STATE».</summary>
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;
}
