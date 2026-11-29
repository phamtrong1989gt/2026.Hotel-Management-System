namespace App.Modules.PMS.Application;

/// <summary>Đầu vào tra giá MỘT ngày (VW-08 — R-04-01-40, 41).</summary>
/// <param name="HotelId">Khách sạn của lời gọi — phải là khách sạn của request.</param>
/// <param name="RoomTypeId">Loại phòng.</param>
/// <param name="PartnerGroupId">Nhóm nguồn khách.</param>
/// <param name="Date">Ngày của đêm (chỉ dùng phần ngày).</param>
/// <param name="RentalType">Kiểu thuê — chỉ nhận <see cref="DayPriceLookupCodes.Day"/>.</param>
/// <param name="RatePlanId">PHẢI trống ở giai đoạn 1.</param>
/// <param name="Minutes">PHẢI trống (thuộc giá theo giờ).</param>
/// <param name="EalType">PHẢI trống (thuộc phụ phí).</param>
public sealed record DayPriceQuery(
    int HotelId,
    int RoomTypeId,
    int PartnerGroupId,
    DateTime? Date,
    string? RentalType = DayPriceLookupCodes.Day,
    int? RatePlanId = null,
    int? Minutes = null,
    string? EalType = null);
