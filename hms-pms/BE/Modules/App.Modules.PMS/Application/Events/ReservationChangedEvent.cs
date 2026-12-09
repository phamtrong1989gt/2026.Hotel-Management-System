namespace App.Modules.PMS.Application.Events;

/// <summary>
/// EV-20 — đơn đã thay đổi (F-06-04 R-06-04-28): MỘT sự kiện cho mỗi phòng-đơn bị ảnh hưởng, mọi sự kiện của CÙNG một lệnh mang CÙNG <paramref name="RequestId"/> (MOD-14 gộp một email);
/// <paramref name="Kind"/> ∈ <c>DOI_NGAY</c> · <c>THEM_PHONG</c> · <c>DOI_NHOM_NGUON_KHACH</c> · <c>DOI_DOI_TAC</c> · <c>DOI_LOAI_PHONG</c> (đợt 2 chưa phát <c>DOI_RENTAL_TYPE</c>, <c>SUA_GIO_THUC</c>). <c>BatchId</c> trống (đơn lẻ). Phát trong giao dịch, trước commit.
/// </summary>
public sealed record ReservationChangedEvent(int HotelId, int ReservationId, int ReservationRoomId, string Kind, DateTime? OldFrom, DateTime? OldTo, DateTime? NewFrom, DateTime? NewTo, string RequestId, string? BatchId = null);
