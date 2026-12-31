namespace App.Modules.PMS.Application;

/// <summary>Một loại phòng ĐÃ ghép với Hotel Link. <see cref="Total"/> = quỹ phòng (phòng cho thuê đang Sử dụng); <see cref="Inactive"/> = loại đã ngừng dùng ⇒ luôn đẩy 0 (R-16-04-2).</summary>
public sealed record ChannelRoomInfo(int RoomTypeId, string Name, string ChannelRoomCode, string ChannelRoomName, int Total, int Reserve, bool Inactive);
