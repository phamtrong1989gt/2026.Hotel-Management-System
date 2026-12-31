namespace App.Tests.PMS.Modules.ChannelConfig;

/// <summary>Một yêu cầu máy chủ giả nhận được.</summary>
public sealed record SentHotelLinkRequest(string Path, string Authorization, string Body);
