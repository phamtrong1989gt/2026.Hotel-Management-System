namespace App.Modules.PMS.Application;

/// <summary>Đầu vào tra giá theo KHOẢNG ngày (VW-08 — R-04-01-42, 43).</summary>
/// <param name="HotelId">Khách sạn của lời gọi — phải là khách sạn của request.</param>
/// <param name="RoomTypeIds">Một hoặc nhiều loại phòng (mã trùng được gộp).</param>
/// <param name="PartnerGroupId">Đúng một nhóm nguồn khách.</param>
/// <param name="FromDate">Từ ngày (tính cả).</param>
/// <param name="ToDate">Đến ngày (tính cả); khoảng tối đa 720 ngày.</param>
/// <param name="RentalType">Kiểu thuê — chỉ nhận <see cref="DayPriceLookupCodes.Day"/>.</param>
/// <param name="RatePlanId">PHẢI trống ở giai đoạn 1.</param>
/// <param name="Minutes">PHẢI trống (thuộc giá theo giờ).</param>
/// <param name="EalType">PHẢI trống (thuộc phụ phí).</param>
public sealed record DayPriceRangeQuery(
    int HotelId,
    IReadOnlyList<int>? RoomTypeIds,
    int PartnerGroupId,
    DateTime? FromDate,
    DateTime? ToDate,
    string? RentalType = DayPriceLookupCodes.Day,
    int? RatePlanId = null,
    int? Minutes = null,
    string? EalType = null);
