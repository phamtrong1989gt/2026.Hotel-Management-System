namespace App.Modules.PMS.Application;

/// <summary>
/// Số tiền tổng hợp của MỘT đơn qua VW-05 (<see cref="IFolioTransactionView.GetMoneyTotalsAsync"/>) cho dải đầu hộp chi tiết đơn (MOD-06 B3): cùng công thức sáu ô của Folio (R-08-01-13),
/// tính trên mọi giao dịch của đơn (cặp huỷ ở trang 100 tự triệt tiêu). CHỈ ĐỌC.
/// </summary>
/// <param name="ReservationId">Đơn.</param>
/// <param name="PaidNet">Đã thu ròng = −Σ Total giao dịch <c>Nature</c> 1 (gồm cọc, công nợ, đã trừ hoàn) — = <c>TotalPaid</c> của Folio.</param>
/// <param name="RoomPosted">Tiền phòng đã ghi Folio = Σ Total giao dịch <c>Nature</c> 0 mã gán ROOM_DAY / ROOM_HOUR / EAL_IN / EAL_OUT — = <c>TotalRoom</c> của Folio.</param>
/// <param name="ByKind">Tổng giao dịch hiệu lực theo PaymentKind 0..3 (đủ bốn phần tử).</param>
public sealed record FolioMoneyTotals(int ReservationId, decimal PaidNet, decimal RoomPosted, IReadOnlyList<FolioPaymentKindTotal> ByKind);
