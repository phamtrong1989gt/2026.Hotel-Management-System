using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Một dòng ghép; <see cref="ChannelRoomCode"/> trống = «Không đồng bộ».</summary>
public class ChannelRoomMapLineCommand
{
    [Range(1, int.MaxValue, ErrorMessage = "Loại phòng không hợp lệ")]
    public int RoomTypeId { get; set; }

    [MaxLength(100, ErrorMessage = "Mã loại phòng tối đa 100 ký tự")]
    public string? ChannelRoomCode { get; set; }

    public int? ReserveRooms { get; set; }
}
