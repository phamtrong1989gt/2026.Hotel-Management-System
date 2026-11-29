namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Kết quả lệnh Lưu cấu hình khai báo: <see cref="Item"/> = cấu hình sau khi ghi; <see cref="IsDuplicate"/> = <c>true</c> khi trả lại kết quả CŨ của cùng <c>RequestId</c> (ERR-DUP — R-07-05-20). Cùng khuôn <c>ShiftDefinitionSaveResultDTO</c> (#25).
/// </summary>
public class DeclarationSettingSaveResultDTO : ICommandRequestResult
{
    /// <summary>Cấu hình sau khi ghi (trống khi lỗi). Không chứa dữ liệu cá nhân nên được lưu nguyên ở <c>CommandRequest.ResultJson</c>.</summary>
    public DeclarationSettingDTO? Item { get; set; }

    /// <summary><c>true</c> khi đây là kết quả CŨ của cùng <c>RequestId</c> — KHÔNG ghi lần hai.</summary>
    public bool IsDuplicate { get; set; }

    /// <summary>«OK» · «ERR-DUP».</summary>
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;
}
