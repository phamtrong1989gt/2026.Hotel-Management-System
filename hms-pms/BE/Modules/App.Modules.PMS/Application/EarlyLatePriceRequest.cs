namespace App.Modules.PMS.Application;

/// <summary>
/// Đầu vào tra phụ phí đến sớm / về muộn (phần phụ phí của VW-08; R-04-03-33…38). Trường để trống = thiếu ⇒ từ chối lời gọi. Không có <c>RentalType</c>: khi tra phụ phí giá trị đó bị bỏ qua (R-04-03-38).
/// </summary>
/// <param name="HotelId">Khách sạn của loại phòng và nhóm — phải là khách sạn của ngữ cảnh đang chạy.</param>
/// <param name="RoomTypeId">Loại phòng.</param>
/// <param name="PartnerGroupId">Nhóm nguồn khách.</param>
/// <param name="EalType">0 = đến sớm, 1 = về muộn.</param>
/// <param name="Minutes">Số phút lệch so với giờ chuẩn do bên gọi tính (đã cắt giây).</param>
/// <param name="Date">Ngày hệ thống lúc ghi tiền do bên gọi truyền — quyết định giá theo thứ (R-04-03-37).</param>
/// <param name="RatePlanId">Phải trống ở giai đoạn 1.</param>
public sealed record EarlyLatePriceRequest(int HotelId, int? RoomTypeId, int? PartnerGroupId, int? EalType, int? Minutes, DateTime? Date, int? RatePlanId = null);
