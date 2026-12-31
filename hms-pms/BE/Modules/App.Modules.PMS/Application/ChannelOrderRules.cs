using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Luật thuần của đơn kênh (F-16-06, F-16-07).</summary>
public static class ChannelOrderRules
{
    public const string HomeCurrency = "VND";
    public const int ReasonMaxLength = 200;
    public const int PersonalDataDays = 30;
    public const int MaxAttempts = 5;
    public const int BookingNoteMaxLength = 2000;

    /// <summary>Thời hạn một lượt áp đang giữ đơn; tiến trình chết thì quá hạn lượt sau nhận lại.</summary>
    public static readonly TimeSpan ClaimDuration = TimeSpan.FromMinutes(10);

    public static readonly TimeSpan BusyDelay = TimeSpan.FromMinutes(1);

    private static readonly int[] _retryMinutes = [1, 2, 5, 10, 30];

    /// <summary>Giãn cách sau lần hỏng thứ <paramref name="attempts"/>; <c>null</c> = hết lượt, đơn thành «Lỗi» (R-16-07-13).</summary>
    public static TimeSpan? RetryDelay(int attempts)
        => attempts < 1 || attempts > MaxAttempts ? null : TimeSpan.FromMinutes(_retryMinutes[attempts - 1]);

    /// <summary>Đơn còn chờ người: «Cần xử lý» hoặc «Lỗi» (R-16-07-18).</summary>
    public static bool IsPending(EChannelOrderStatus status) => status is EChannelOrderStatus.NeedAction or EChannelOrderStatus.Failed;

    /// <summary>Chưa báo «đã nhận» tới khi được áp / xử lý (R-16-06-8).</summary>
    public static bool HoldsAck(ChannelOrder order)
        => (order.Status is EChannelOrderStatus.NeedAction && order.ReasonCode is ChannelOrderReasons.MissingRoomMap or ChannelOrderReasons.InvalidData)
            || order.Status == EChannelOrderStatus.Pending;   // còn chờ áp (vượt lô, khoá bận, đang tự thử lại) thì chưa báo

    /// <summary>Lỗi dữ liệu của một phiên bản đơn (R-16-06-6); <c>null</c> = áp được. Đơn huỷ chỉ cần mã đơn để áp.</summary>
    public static string? Invalid(ChannelOrder order, ChannelOrderContent content)
    {
        if (order.NotificationType == EChannelNotificationType.Cancelled)
            return null;
        if (order.DepartureDate <= order.ArrivalDate)
            return "Ngày trả phòng không sau ngày nhận phòng";
        if (content.Rooms.Count == 0)
            return "Đơn không có dòng phòng";
        if (content.Rooms.Any(x => x.Quantity < 1))
            return "Số phòng của một dòng không hợp lệ";
        if (content.Rooms.Any(x => x.Nights.GroupBy(n => n.Date).Any(g => g.Count() > 1)))
            return "Giá theo đêm của đơn có ngày trùng";
        return content.Rooms.Any(x => x.RoomCode.Length == 0) ? "Đơn có dòng phòng thiếu mã loại phòng" : null;
    }

    /// <summary>Đơn đã đủ cũ để làm trống dữ liệu khách (R-16-06-12).</summary>
    public static bool PersonalDataExpired(DateTime departure, DateTime today) => (today.Date - departure.Date).Days > PersonalDataDays;
}
