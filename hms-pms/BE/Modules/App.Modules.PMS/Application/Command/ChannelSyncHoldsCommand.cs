using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Một ô của lịch kênh.</summary>
public class ChannelSyncHoldsCommand
{
    [Required]
    public int? RoomTypeId { get; set; }

    [Required]
    public DateTime? Date { get; set; }
}
