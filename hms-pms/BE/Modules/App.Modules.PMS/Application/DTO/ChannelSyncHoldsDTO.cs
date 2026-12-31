namespace App.Modules.PMS.Application.DTO;

public class ChannelSyncHoldsDTO
{
    public int Total { get; set; }

    public int Blocked { get; set; }

    public int Held { get; set; }

    public int ChannelHold { get; set; }

    public int Free { get; set; }

    public int Reserve { get; set; }

    public int Base { get; set; }

    public List<ChannelSyncHoldDTO> Rows { get; set; } = [];
}
