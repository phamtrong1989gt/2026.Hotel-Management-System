using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

public class ChannelSyncManualRunDTO
{
    public DateTime At { get; set; }

    public string User { get; set; } = string.Empty;

    public int Cells { get; set; }

    public EChannelSyncResult Result { get; set; }
}
