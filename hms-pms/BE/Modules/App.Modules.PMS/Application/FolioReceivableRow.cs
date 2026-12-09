namespace App.Modules.PMS.Application;

/// <summary>
/// Một dòng giao dịch Receivable (<c>Nature</c> 1, <c>PaymentKind</c> 3) do Folio công bố cho Thu công nợ đối tác (#32) qua <see cref="IFolioReceivableView"/> — CHỈ ĐỌC, gồm cả dòng đã huỷ (trang 100) và dòng đối ứng.
/// </summary>
/// <param name="Id">Mã giao dịch.</param>
/// <param name="ReservationId">Đơn chứa giao dịch.</param>
/// <param name="PartnerId">Đối tác HIỆN TẠI của đơn (R-08-11-7).</param>
/// <param name="BookingReference">Mã đặt phòng của đơn.</param>
/// <param name="DateSystem">Ngày hệ thống của giao dịch.</param>
/// <param name="Total">Thành tiền CÓ DẤU (Receivable gốc âm; dòng đối ứng đảo dấu ngược dấu gốc).</param>
/// <param name="Page">Trang bill (100 = đã huỷ).</param>
/// <param name="ReferentId">Giao dịch được tham chiếu (dòng đối ứng trỏ gốc).</param>
/// <param name="ReferentType">EReferentType: 0 Cancel, 1 CreateCancel, 2 Edit (đối ứng đảo dấu / điều chỉnh), 3 Replace.</param>
public sealed record FolioReceivableRow(int Id, int ReservationId, int PartnerId, string BookingReference, DateTime DateSystem, decimal Total, int Page, int? ReferentId, byte? ReferentType);
