namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh K54 «Mở lại» (POST Reopen; R-13-03-14): lý do mở lại 1–500 ký tự sau khi cắt (chỉ ghi nhật ký).</summary>
public class ReopenComplaintCommand : ComplaintStateCommand
{
    /// <summary>Lý do mở lại.</summary>
    public string? Reason { get; set; }
}
