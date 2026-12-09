namespace App.Modules.PMS.Application.Events;

/// <summary>
/// Sự kiện EV-30 «hai hồ sơ khách đã gộp» (F-03-07 R-03-07-25/26) — đúng MỘT sự kiện mỗi lần gộp, phát qua <see cref="IEventPublisher"/> TRONG giao dịch TX-20 (A-55 outbox chờ lõi).
/// Bên nhận (MOD-06, MOD-07 F-07-06, MOD-09, MOD-14) tự đổi tham chiếu khách TRONG bảng của mình từ <paramref name="MergedCustomerId"/> sang <paramref name="KeepCustomerId"/>, chỉ bản ghi cùng <paramref name="HotelId"/>. Không dữ liệu cá nhân.
/// </summary>
/// <param name="KeepCustomerId">Hồ sơ giữ.</param>
/// <param name="MergedCustomerId">Hồ sơ bị gộp.</param>
/// <param name="HotelId">Khách sạn của hai hồ sơ (phong bì).</param>
/// <param name="OccurredAt">Thời điểm ghi.</param>
/// <param name="ActorUserId">Người thực hiện.</param>
public sealed record CustomerMergedEvent(int KeepCustomerId, int MergedCustomerId, int HotelId, DateTime OccurredAt, int ActorUserId);
