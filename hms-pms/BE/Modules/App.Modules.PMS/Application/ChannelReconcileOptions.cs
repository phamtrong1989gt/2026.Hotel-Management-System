namespace App.Modules.PMS.Application;

/// <summary>Cấu hình job đối soát kênh bán — <c>Pms:ChannelReconcile</c>.</summary>
public sealed class ChannelReconcileOptions
{
    public const string Section = "Pms:ChannelReconcile";

    public bool Enabled { get; set; } = true;
}
