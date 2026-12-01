namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả lệnh lưu thông tin khách (R-08-01-25): <c>ResultCode</c> = <c>OK</c> / <c>ERR-DUP</c> / <c>ERR-STATE</c>; <c>Deleted</c> = sáu ô trống nên dòng đã có bị xoá (hoặc không tạo dòng).</summary>
public class FolioPageInfoSaveResultDTO : ICommandRequestResult
{
    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = string.Empty;

    /// <summary>Có thay đổi thật không.</summary>
    public bool Changed { get; set; }

    /// <summary>Sáu ô trống ⇒ không có dòng sau lệnh.</summary>
    public bool Deleted { get; set; }

    /// <summary>Thông tin sau lệnh (kèm phiên bản kế tiếp).</summary>
    public FolioPageInfoDTO? Info { get; set; }
}
