namespace App.Modules.PMS.Application;

/// <summary>Kết quả tra giá MỘT ngày (R-04-01-40, 41). Bên gọi tự quyết định chặn hay cho nhập giá thủ công (GAP-02).</summary>
public sealed record DayPriceLookupResult
{
    /// <summary>Lời gọi được nhận; sai ⇒ xem <see cref="ErrorCode"/>, không có giá.</summary>
    public bool IsAccepted { get; init; }

    /// <summary>Mã từ chối cả lời gọi.</summary>
    public string? ErrorCode { get; init; }

    /// <summary>Thông điệp từ chối.</summary>
    public string? ErrorMessage { get; init; }

    /// <summary>Giá một đêm (0 là giá hợp lệ); trống khi thiếu giá.</summary>
    public decimal? Price { get; init; }

    /// <summary>Cờ giá đã gồm thuế phí của ô (có thể trống — bên gọi phân giải theo dịch vụ <c>ROOM_DAY</c>).</summary>
    public bool? IsNET { get; init; }

    /// <summary>Cơ sở giá — <see cref="DayPriceLookupCodes.Day"/> khi có giá.</summary>
    public string? PriceBasis { get; init; }

    /// <summary>Lý do thiếu giá (<see cref="DayPriceLookupCodes.MissingPrice"/>).</summary>
    public string? Reason { get; init; }

    /// <summary>Câu nêu ngày, loại phòng, nhóm nguồn khách khi thiếu giá.</summary>
    public string? Message { get; init; }
}
