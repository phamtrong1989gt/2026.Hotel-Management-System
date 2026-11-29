namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả lệnh Lưu tham số ca (R-10-06-14 / 22): <c>ResultCode</c> = <c>OK</c> / <c>ERR-DUP</c> / <c>ERR-STATE</c>; <c>Changed</c> = false khi sáu giá trị y nguyên (không nhật ký, không đổi <c>UpdatedDate</c>).</summary>
public class ShiftSettingSaveResultDTO : ICommandRequestResult
{
    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = string.Empty;

    /// <summary>Có thay đổi thật không.</summary>
    public bool Changed { get; set; }

    /// <summary>Cấu hình sau lệnh (kèm <c>UpdatedDate</c> mới làm phiên bản kế tiếp).</summary>
    public ShiftSettingDTO? Setting { get; set; }
}
