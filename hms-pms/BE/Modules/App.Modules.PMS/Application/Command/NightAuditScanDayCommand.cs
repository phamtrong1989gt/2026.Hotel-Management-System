namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh Chạy lại riêng ngày (POST ScanDay; R-11-06-26): chạy lại đúng ngày <see cref="Date"/> của lượt <see cref="ScanRunId"/> với cùng bộ lọc của lượt.</summary>
public class NightAuditScanDayCommand
{
    /// <summary>Mã lượt rà soát.</summary>
    public string? ScanRunId { get; set; }

    /// <summary>Ngày cần chạy lại (trong khoảng của lượt).</summary>
    public DateTime? Date { get; set; }
}
