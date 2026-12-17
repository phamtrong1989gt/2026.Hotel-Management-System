namespace App.Modules.PMS.Application;

/// <summary>
/// Một mức đối soát: các đêm cách ngày hệ thống từ <see cref="FirstOffset"/> đến <see cref="LastOffset"/> (tính cả hai đầu) được xếp đối soát lại mỗi <see cref="Every"/>;
/// <see cref="Every"/> = <c>null</c> ⇒ mỗi đêm một lần.
/// </summary>
public sealed record ChannelReconcileTier(int FirstOffset, int LastOffset, TimeSpan? Every);
