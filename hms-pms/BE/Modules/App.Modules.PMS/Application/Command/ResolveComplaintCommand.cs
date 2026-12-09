namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh K53 «Đã xử lý xong» (POST Resolve; R-13-03-9…13): cách xử lý 1–2000 ký tự sau khi cắt.</summary>
public class ResolveComplaintCommand : ComplaintStateCommand
{
    /// <summary>Cách xử lý (ghi chú kết quả).</summary>
    public string? ResolvedNote { get; set; }
}
