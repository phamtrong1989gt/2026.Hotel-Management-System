namespace App.Tests.PMS.Modules.ChannelSync;

/// <summary>Giờ thật lúc bộ test chạy: kho tình trạng ghi mốc bằng đồng hồ thật nên «bây giờ» của test phải theo nó.</summary>
public static class ChannelSyncClock
{
    public static DateTime Now => PTCore.Common.AppClock.Now;
}
