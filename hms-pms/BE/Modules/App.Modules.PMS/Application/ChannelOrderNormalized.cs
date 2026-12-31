using App.Modules.PMS.Application.HotelLink;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Kết quả chuẩn hoá một thông báo đơn của Hotel Link. <see cref="InvalidReason"/> có giá trị ⇒ vẫn ghi hộp thư nhưng «Cần xử lý» (R-16-06-6).</summary>
public sealed record ChannelOrderNormalized(string Code, EChannelNotificationType Type, ChannelOrderContent Content, string ContentJson, string VersionHash)
{
    /// <summary>Chỉ người xử lý: vào «Cần xử lý», hệ thống không tự áp (đơn không đọc được, loại thông báo lạ).</summary>
    public bool Manual { get; init; }

    /// <summary>Đơn thô Hotel Link gửi, để ghi bản tối giản khi bản đầy đủ không ghi được.</summary>
    public HotelLinkBooking? Source { get; init; }

    public string? OtaReference { get; init; }

    public string? SourceName { get; init; }

    public DateTime ArrivalDate { get; init; }

    public DateTime DepartureDate { get; init; }

    public int RoomCount { get; init; }

    public string? RoomsText { get; init; }

    public decimal TotalAmount { get; init; }

    public string? InvalidReason { get; init; }
}
