namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng bảng Kết quả kiểm (F-11-02 / F-11-03 M1; R-11-02-9): MỖI cặp (mã kiểm, module) một dòng, kể cả kiểm đạt.</summary>
public class NightAuditCheckRowDTO
{
    /// <summary>Mã kiểm.</summary>
    public string CheckCode { get; set; } = string.Empty;

    /// <summary>Module đăng ký.</summary>
    public string Module { get; set; } = string.Empty;

    /// <summary>Trạng thái: <c>PASS</c> · <c>BLOCK</c> · <c>HIGH</c> · <c>REASON</c> · <c>WARN</c> · <c>ERROR</c> · <c>TIMEOUT</c>.</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>Tổng số vướng thật của kiểm.</summary>
    public int IssueCount { get; set; }

    /// <summary>Thời gian chạy (ms).</summary>
    public long DurationMs { get; set; }
}
