using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Đẩy tay: đúng danh sách ô, không có đẩy cả khoảng (R-16-05-4).</summary>
public class ChannelSyncPushCommand
{
    [Required]
    public List<ChannelSyncPushCellCommand>? Cells { get; set; }
}
