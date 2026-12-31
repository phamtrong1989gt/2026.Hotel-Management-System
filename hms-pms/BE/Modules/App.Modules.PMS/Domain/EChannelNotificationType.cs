using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>Loại thông báo của đơn kênh — <c>ChannelOrder.NotificationType</c> (bắt đầu từ 1).</summary>
public enum EChannelNotificationType : byte
{
    [Display(Name = "Mới")]
    New = 1,

    [Display(Name = "Sửa")]
    Modified = 2,

    [Display(Name = "Huỷ")]
    Cancelled = 3,
}
