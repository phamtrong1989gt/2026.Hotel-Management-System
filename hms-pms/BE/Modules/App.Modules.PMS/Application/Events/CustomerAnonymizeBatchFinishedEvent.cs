using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Events;

/// <summary>
/// Sự kiện EV-26 «lô thao tác hàng loạt kết thúc» cho lô ẩn danh hoá khách (F-03-05 R-03-05-35) — phát SAU mọi EV-24 của các dòng, khi lô sang Hoàn tất / Hoàn tất có lỗi.
/// Loại thao tác <c>ANONYMIZE_CUSTOMER</c>; mã đơn trống nên MOD-14 bỏ qua. Không dữ liệu cá nhân.
/// </summary>
/// <param name="HotelId">Khách sạn của lô (phong bì).</param>
/// <param name="BatchId">Lô.</param>
/// <param name="OperationType">Loại thao tác.</param>
/// <param name="Status">Trạng thái cuối (SM-09).</param>
/// <param name="Processed">Số dòng Đã xử lý.</param>
/// <param name="Skipped">Số dòng Bỏ qua.</param>
/// <param name="Error">Số dòng Lỗi.</param>
/// <param name="OccurredAt">Thời điểm.</param>
public sealed record CustomerAnonymizeBatchFinishedEvent(int HotelId, int BatchId, string OperationType, EBatchStatus Status, int Processed, int Skipped, int Error, DateTime OccurredAt);
