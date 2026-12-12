namespace App.Modules.PMS.Application;

/// <summary>Một khoản SẮP ghi vào bill (phí huỷ), để cổng huỷ kiểm số dư SAU khi ghi mà chưa ghi gì (R-06-11-17, R-08-09-34).</summary>
/// <param name="FolioReservationRoomId">Folio nhận khoản (null = sổ quỹ chung).</param>
/// <param name="Page">Trang nhận khoản.</param>
/// <param name="Total">Thành tiền có dấu (phí = số dương).</param>
public sealed record FolioPlannedAmount(int? FolioReservationRoomId, int Page, decimal Total);
