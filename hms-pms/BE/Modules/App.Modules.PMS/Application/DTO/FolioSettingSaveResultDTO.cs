namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả lệnh lưu cấu hình Folio (R-08-10-12 / 18): <c>ResultCode</c> = <c>OK</c> / <c>ERR-DUP</c> / <c>ERR-STATE</c>; <c>Changed</c> = false khi ba giá trị y nguyên (không nhật ký, không đổi <c>UpdatedDate</c>).</summary>
public class FolioSettingSaveResultDTO : ICommandRequestResult
{
    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = string.Empty;

    /// <summary>Có thay đổi thật không.</summary>
    public bool Changed { get; set; }

    /// <summary>Cấu hình sau lệnh (kèm phiên bản kế tiếp).</summary>
    public FolioSettingDTO? Setting { get; set; }
}
