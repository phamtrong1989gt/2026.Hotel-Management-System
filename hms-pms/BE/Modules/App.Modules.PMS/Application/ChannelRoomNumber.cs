namespace App.Modules.PMS.Application;

/// <summary>
/// Số của một (loại phòng đã ghép, đêm): quỹ phòng − khoá − đang giữ chỗ − đơn kênh chờ = <see cref="Free"/> (có thể ÂM);
/// <see cref="Value"/> = số cần đẩy = max(0, Free − giữ lại), loại đã ngừng thì 0 (R-16-04-1, -2).
/// </summary>
public sealed record ChannelRoomNumber(int RoomTypeId, DateTime Night, int Total, int Blocked, int Held, int ChannelHold, int Reserve, int Free, int Value);
