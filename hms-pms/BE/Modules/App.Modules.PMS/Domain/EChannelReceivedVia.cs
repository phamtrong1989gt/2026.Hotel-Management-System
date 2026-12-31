using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>Vì sao có lượt kéo đã nhận đơn này — <c>ChannelOrder.ReceivedVia</c> (bắt đầu từ 1).</summary>
public enum EChannelReceivedVia : byte
{
    [Display(Name = "Hotel Link gửi sang")]
    Webhook = 1,

    [Display(Name = "PMS kéo theo lịch")]
    Schedule = 2,

    [Display(Name = "Bấm Kéo ngay")]
    Manual = 3,
}
