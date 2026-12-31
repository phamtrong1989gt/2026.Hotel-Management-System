namespace App.Modules.PMS.Application;

/// <summary>Một phòng đang giữ chỗ của một đêm. Đơn kênh chờ giữ <c>n</c> phòng thì ra <c>n</c> dòng, để tổng số dòng = quỹ phòng − còn trống (R-16-05-10).</summary>
public sealed record ChannelHoldLine(ChannelHoldKind Kind, string? Room, string Code, string? Guest, DateTime From, DateTime? To);
