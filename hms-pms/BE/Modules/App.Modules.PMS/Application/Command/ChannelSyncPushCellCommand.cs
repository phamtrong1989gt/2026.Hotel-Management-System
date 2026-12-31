using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Một ô người dùng muốn đẩy.</summary>
public class ChannelSyncPushCellCommand
{
    [Required]
    public int? RoomTypeId { get; set; }

    [Required]
    public DateTime? Date { get; set; }

    [Required]
    public int? Quantity { get; set; }
}
