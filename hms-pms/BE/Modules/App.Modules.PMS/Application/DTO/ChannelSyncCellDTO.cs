namespace App.Modules.PMS.Application.DTO;

public class ChannelSyncCellDTO
{
    public DateTime Date { get; set; }

    /// <summary>Còn trống của PMS (đã trừ khoá, đang giữ chỗ, đơn kênh chờ); có thể âm.</summary>
    public int Free { get; set; }

    /// <summary>Số sẽ đẩy mặc định = max(0, còn trống − giữ lại).</summary>
    public int Base { get; set; }

    public int Blocked { get; set; }

    public int Held { get; set; }

    public int ChannelHold { get; set; }
}
