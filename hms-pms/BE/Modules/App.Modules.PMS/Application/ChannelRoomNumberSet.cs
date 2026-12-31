namespace App.Modules.PMS.Application;

/// <summary>Số phòng của mọi loại đã ghép trong một khoảng đêm, cùng tên các loại chưa ghép.</summary>
public sealed record ChannelRoomNumberSet(DateTime SystemDate, IReadOnlyList<ChannelRoomInfo> Rooms, IReadOnlyList<ChannelRoomNumber> Numbers, IReadOnlyList<string> Unmapped);
