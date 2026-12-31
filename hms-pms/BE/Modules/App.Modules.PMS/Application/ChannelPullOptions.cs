namespace App.Modules.PMS.Application;

/// <summary>Cấu hình job kéo đơn kênh bán (<c>Pms:ChannelPull</c>).</summary>
public sealed class ChannelPullOptions
{
    public const string Section = "Pms:ChannelPull";

    public bool Enabled { get; set; } = true;
}
