namespace App.Modules.PMS.Application;

/// <summary>Một ô cần đẩy. <see cref="Manual"/> = số người dùng nhập; <c>null</c> = số PMS tính tại lúc gửi.</summary>
public sealed record ChannelPushTarget(int RoomTypeId, DateTime Night, int? Manual);
