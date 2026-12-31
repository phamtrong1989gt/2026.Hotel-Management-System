using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>Trạng thái đơn kênh trong hộp thư — <c>ChannelOrder.Status</c> (F-16-07).</summary>
public enum EChannelOrderStatus : byte
{
    [Display(Name = "Chờ áp")]
    Pending = 0,

    [Display(Name = "Đã vào đặt phòng")]
    Applied = 1,

    [Display(Name = "Cần xử lý")]
    NeedAction = 2,

    [Display(Name = "Lỗi")]
    Failed = 3,

    [Display(Name = "Đã xử lý tay")]
    Handled = 4,

    [Display(Name = "Chạy thử")]
    TestOnly = 5,

    [Display(Name = "Bỏ qua")]
    Ignored = 6,

    [Display(Name = "Đã có bản mới hơn")]
    Superseded = 7,
}
