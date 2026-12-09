namespace App.Modules.PMS.Application.DTO;

/// <summary>Một ngày của lượt rà soát (R-11-06-16, 26): <see cref="Done"/> = false là «Chưa rà soát xong» (kiểm quá hạn / lượt gián đoạn) — nút Chạy lại riêng ngày.</summary>
public class NightAuditScanDayDTO
{
    /// <summary>Ngày D.</summary>
    public DateTime Date { get; set; }

    /// <summary>Đã rà soát xong.</summary>
    public bool Done { get; set; }

    /// <summary>Tổng số vướng thật của ngày.</summary>
    public int IssueCount { get; set; }

    /// <summary>Thời gian chạy (ms).</summary>
    public long DurationMs { get; set; }
}
