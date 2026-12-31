using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>Việc ghi ở nhật ký Hotel Link (<c>ChannelSyncLog.Operation</c>).</summary>
public enum EChannelSyncOp : byte
{
    [Display(Name = "Đẩy phòng trống")]
    Push = 1,

    [Display(Name = "Nhận đơn")]
    Receive = 2,

    [Display(Name = "Báo đã nhận")]
    Ack = 3,

    /// <summary>Lấy loại phòng hoặc kiểm tra kết nối.</summary>
    [Display(Name = "Lấy loại phòng")]
    Catalog = 4,
}
