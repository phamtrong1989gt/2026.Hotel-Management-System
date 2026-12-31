namespace App.Modules.PMS.Application;

/// <summary>Số của một (loại, đêm) kèm danh sách phòng đang giữ chỗ làm ra số đó.</summary>
public sealed record ChannelNightHolds(ChannelRoomInfo Room, ChannelRoomNumber Number, IReadOnlyList<ChannelHoldLine> Lines);
