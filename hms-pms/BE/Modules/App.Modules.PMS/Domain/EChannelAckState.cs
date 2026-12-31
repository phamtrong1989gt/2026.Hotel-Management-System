using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>Đã báo «đã nhận» cho Hotel Link chưa — <c>ChannelOrder.AckState</c>.</summary>
public enum EChannelAckState : byte
{
    [Display(Name = "Chờ báo lại")]
    Waiting = 0,

    [Display(Name = "Đã báo")]
    Acked = 1,

    [Display(Name = "Không báo")]
    NotNeeded = 2,
}
