namespace App.Modules.PMS.Application;

/// <summary>Cấu hình job đẩy phòng trống (<c>Pms:ChannelPush</c>).</summary>
public sealed class ChannelPushOptions
{
    public const string Section = "Pms:ChannelPush";

    public bool Enabled { get; set; } = true;
}
