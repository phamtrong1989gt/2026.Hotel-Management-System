namespace App.Modules.PMS.Application;

/// <summary>Kết quả một ô. <see cref="Held"/> = số Hotel Link giữ trước khi gửi (<c>null</c> = chưa biết).</summary>
public sealed record ChannelPushCell(int RoomTypeId, DateTime Night, ChannelCellState State, int? Quantity, int? Held, string? Message);
