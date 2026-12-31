namespace App.Modules.PMS.Application.DTO;

/// <summary>Dải số (R-16-05-11). Số ô lệch và ô số 0 do giao diện đếm từ lịch.</summary>
public class ChannelSyncStatusDTO
{
    public bool? AuthOk { get; set; }

    public bool PushEnabled { get; set; }

    public int PushIntervalMinutes { get; set; }

    public DateTime? AutoAt { get; set; }

    public bool? AutoOk { get; set; }

    public int AutoCells { get; set; }

    public string? AutoMessage { get; set; }

    /// <summary>Quá 3 chu kỳ chưa chạy lại.</summary>
    public bool AutoOverdue { get; set; }

    public DateTime? PullAt { get; set; }

    public bool? PullOk { get; set; }

    public int PullOrders { get; set; }

    /// <summary>Lần kéo gần nhất lỗi hoặc cũ hơn 10 phút ⇒ hộp xác nhận đẩy tay thêm câu cảnh báo (R-16-05-8).</summary>
    public bool PullStale { get; set; }

    public ChannelSyncManualRunDTO? Manual { get; set; }
}
