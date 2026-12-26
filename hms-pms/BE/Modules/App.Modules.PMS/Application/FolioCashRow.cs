namespace App.Modules.PMS.Application;

/// <summary>Một dòng giao dịch HIỆU LỰC dùng để so tiền thật của bill trước và sau Chuyển / Chia (<see cref="FolioRules.FindCashNegative"/>, R-08-05-12 (c)).</summary>
/// <param name="Id">Mã giao dịch; dòng sắp ghi chưa có mã đặt 0.</param>
/// <param name="FolioReservationRoomId">Folio; null = sổ quỹ chung.</param>
/// <param name="Page">Trang.</param>
/// <param name="Nature">Nature của giao dịch.</param>
/// <param name="PaymentKind">Loại thanh toán.</param>
/// <param name="Total"><c>Total</c> có dấu.</param>
public sealed record FolioCashRow(int Id, int? FolioReservationRoomId, int Page, byte Nature, byte? PaymentKind, decimal Total);
