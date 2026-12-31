namespace App.Modules.PMS.Application.DTO;

public class ChannelSyncLogDetailDTO : ChannelSyncLogDTO
{
    public string? RequestPayload { get; set; }

    public string? ResponsePayload { get; set; }
}
