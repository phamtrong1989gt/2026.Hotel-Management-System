using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Trạng thái của MỘT lượt lưu bảng giá giờ, để nhánh bắt lỗi biết lượt đó có đang bật bảng hay không.</summary>
internal sealed class TicketPriceForHourTableWrite
{
    /// <summary>Bảng đã ghi (hoặc bảng không đổi gì).</summary>
    public TicketPriceForHour? Header { get; set; }

    /// <summary>Lượt này chuyển bảng sang «đang áp dụng».</summary>
    public bool Activating { get; set; }
}
