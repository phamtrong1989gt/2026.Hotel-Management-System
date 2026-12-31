using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Tên đọc được của việc ghi trong nhật ký đơn kênh (màn hình không hiện mã kỹ thuật).</summary>
public static class ChannelOrderActionNames
{
    public static string Of(string action) => action switch
    {
        ChannelOrderActions.Received => "Nhận đơn",
        ChannelOrderActions.Applied => "Vào đặt phòng",
        ChannelOrderActions.NeedAction => "Cần xử lý",
        ChannelOrderActions.Failed => "Lỗi",
        ChannelOrderActions.Retry => "Thử lại",
        ChannelOrderActions.Overbook => "Áp dù hết phòng",
        ChannelOrderActions.Handled => "Đã xử lý tay",
        ChannelOrderActions.Ignored => "Bỏ qua",
        ChannelOrderActions.Acked => "Đã báo kênh nhận đơn",
        ChannelOrderActions.Superseded => "Có bản mới hơn",
        _ => "Khác",
    };
}
