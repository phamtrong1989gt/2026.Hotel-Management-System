namespace App.Modules.PMS.Application.Events;

/// <summary>
/// Sự kiện EV-24 «khách được ẩn danh hoá» (F-03-05 R-03-05-21/35) — MOD-03 phát qua <see cref="IEventPublisher"/> TRONG giao dịch ghi, SAU khi đã che hồ sơ (A-55 outbox chờ lõi).
/// Bên nhận (MOD-06, MOD-07 F-07-06, MOD-09, MOD-13 K56, MOD-14) truy vấn theo <paramref name="CustomerId"/> kèm <paramref name="HotelId"/> của phong bì và CHỈ ghi bảng của chính mình (R-03-05-22).
/// Payload KHÔNG mang dữ liệu cá nhân hay lý do.
/// </summary>
/// <param name="CustomerId">Khách đã ẩn danh hoá.</param>
/// <param name="HotelId">Khách sạn của khách (phong bì — DC-10).</param>
/// <param name="OccurredAt">Thời điểm ghi.</param>
/// <param name="ActorUserId">Người thực hiện.</param>
/// <param name="BatchId">Lô ẩn danh hoá (null khi ẩn danh từng khách).</param>
public sealed record CustomerAnonymizedEvent(int CustomerId, int HotelId, DateTime OccurredAt, int ActorUserId, int? BatchId);
