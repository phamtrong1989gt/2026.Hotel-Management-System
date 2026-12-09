using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Events;

/// <summary>
/// EV-26 «lô sang trạng thái cuối» của lô buồng phòng (F-05-03 R-05-03-19): phát MỖI lần lô sang Hoàn tất, Hoàn tất có lỗi hoặc Dừng do ERR-DAY (kể cả sau Thử lại / Tiếp tục), mã đơn trống để MOD-14 bỏ qua.
/// Chưa có bên nhận; phát qua <see cref="IEventPublisher"/> H3 (chưa <c>EventId</c> — outbox chờ A-55).
/// </summary>
/// <param name="HotelId">Khách sạn.</param>
/// <param name="BatchId">Lô.</param>
/// <param name="Status">Trạng thái cuối.</param>
/// <param name="Processed">Số dòng Đã xử lý.</param>
/// <param name="Skipped">Số dòng Bỏ qua.</param>
/// <param name="Error">Số dòng Lỗi.</param>
/// <param name="NotProcessed">Số dòng Chưa xử lý.</param>
/// <param name="OccurredAt">Thời điểm (UTC+7).</param>
public sealed record HousekeepingBatchFinishedEvent(int HotelId, int BatchId, EBatchStatus Status, int Processed, int Skipped, int Error, int NotProcessed, DateTime OccurredAt);
