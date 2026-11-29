namespace App.Modules.PMS.Application;

/// <summary>Đầu vào tra giá giờ (phần giá giờ của VW-08, R-04-02-34…39).</summary>
/// <param name="HotelId">Khách sạn của lời gọi — phải trùng khách sạn đang mở.</param>
/// <param name="RoomTypeId">Loại phòng (bắt buộc).</param>
/// <param name="PartnerGroupId">Nhóm nguồn khách (bắt buộc).</param>
/// <param name="Minutes">Số phút nguyên, bên gọi đã cắt giây (bắt buộc, không âm); MOD-04 tự trừ phút ân hạn.</param>
/// <param name="Date">Ngày hệ thống lúc ghi tiền do bên gọi truyền (bắt buộc, R-04-02-36).</param>
/// <param name="RatePlanId">Phải trống ở giai đoạn 1.</param>
/// <param name="EalType">Phải trống: có giá trị nghĩa là tra phụ phí (dịch vụ khác).</param>
public sealed record HourPriceRequest(int HotelId, int? RoomTypeId, int? PartnerGroupId, int? Minutes, DateTime? Date, int? RatePlanId = null, int? EalType = null);
