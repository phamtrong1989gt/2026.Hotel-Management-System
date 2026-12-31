namespace App.Modules.PMS.Application;

/// <summary>Kết quả một lượt kéo; <see cref="Message"/> là câu cho người bấm «Kéo ngay».</summary>
public sealed record ChannelPullResult(ChannelPullOutcome Outcome, int NewOrders, string? Message);
