using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Events;

/// <summary>
/// EV-26 — lô MOD-06 sang trạng thái cuối (Hoàn tất / Hoàn tất có lỗi / Dừng do ERR-DAY), kể cả sau Thử lại / Tiếp tục (R-06-11-34): phát SAU CÙNG, sau mọi sự kiện của các dòng;
/// mang <c>BatchId</c>, loại thao tác, mã đơn và số dòng theo kết quả. KHÔNG dữ liệu cá nhân.
/// </summary>
/// <param name="HotelId">Khách sạn.</param>
/// <param name="BatchId">Lô.</param>
/// <param name="OperationType">Mã loại thao tác (<c>M06-BATCH_*</c>).</param>
/// <param name="ReservationId">Đơn.</param>
/// <param name="Status">Trạng thái cuối.</param>
/// <param name="Processed">Số dòng Đã xử lý.</param>
/// <param name="Skipped">Số dòng Bỏ qua (gồm HOLD).</param>
/// <param name="Error">Số dòng Lỗi.</param>
/// <param name="NotProcessed">Số dòng Chưa xử lý.</param>
/// <param name="OccurredAt">Thời điểm (UTC+7).</param>
public sealed record ReservationBatchFinishedEvent(int HotelId, int BatchId, string OperationType, int ReservationId, EBatchStatus Status, int Processed, int Skipped, int Error, int NotProcessed, DateTime OccurredAt);
