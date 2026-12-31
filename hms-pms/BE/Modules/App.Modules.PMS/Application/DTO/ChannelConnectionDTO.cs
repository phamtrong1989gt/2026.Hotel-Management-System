using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Toàn bộ dữ liệu của trang «Cấu hình Hotel Link» trong MỘT lời gọi. Không bao giờ mang khoá xác thực.</summary>
public class ChannelConnectionDTO
{
    /// <summary><c>Hotel.ChannelSyncEnabled</c>.</summary>
    public bool Active { get; set; }

    /// <summary>Mốc khoá lạc quan chung của bốn thẻ; null = khách sạn chưa có dòng cấu hình.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Máy chủ có tài khoản Hotel Link nên bật được.</summary>
    public bool Available { get; set; }

    /// <summary>Mức của dải trạng thái: <c>off · unset · failed · test · noPush · ok</c>.</summary>
    public string Band { get; set; } = string.Empty;

    public string? PropertyCode { get; set; }

    public bool HasAuthKey { get; set; }

    /// <summary>Khoá đã lưu không giải mã được, phải nhập lại.</summary>
    public bool AuthKeyUnreadable { get; set; }

    public EChannelMode Mode { get; set; }

    public DateTime? LastAuthAt { get; set; }

    public bool? LastAuthOk { get; set; }

    public bool PushEnabled { get; set; }

    public int PushIntervalMinutes { get; set; }

    public int PushDays { get; set; }

    public bool PullEnabled { get; set; }

    public int PullIntervalMinutes { get; set; }

    public int PullLookbackDays { get; set; }

    public DateTime? LastPushAt { get; set; }

    public bool? LastPushOk { get; set; }

    public int? LastPushCells { get; set; }

    public string? LastPushMessage { get; set; }

    /// <summary>Giờ của lượt kéo đơn ĐẠT gần nhất (lượt hỏng không đè).</summary>
    public DateTime? LastPullAt { get; set; }

    public bool? LastPullOk { get; set; }

    /// <summary>Số đơn / phiên bản mới của lượt kéo ĐẠT gần nhất.</summary>
    public int? LastPullOrders { get; set; }

    public string? LastPullMessage { get; set; }

    public DateTime? LastOrderAt { get; set; }

    /// <summary>Địa chỉ webhook — chỉ có với người được sửa.</summary>
    public string? WebhookUrl { get; set; }

    public bool WebhookHidden { get; set; }

    public int? BookingStatusId { get; set; }

    public int? PartnerId { get; set; }

    public int? PaymentId { get; set; }

    public DateTime? RoomCatalogAt { get; set; }

    public List<ChannelRoomMapRowDTO> RoomTypes { get; set; } = [];

    public List<ChannelRoomOptionDTO> ChannelRooms { get; set; } = [];

    public List<ChannelOptionDTO> BookingStatuses { get; set; } = [];

    public List<ChannelOptionDTO> Partners { get; set; } = [];

    public List<ChannelOptionDTO> Payments { get; set; } = [];
}
