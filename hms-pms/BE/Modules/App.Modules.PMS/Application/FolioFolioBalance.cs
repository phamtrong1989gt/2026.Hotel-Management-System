namespace App.Modules.PMS.Application;

/// <summary>Số dư MỘT Folio của đơn (VW-06): tổng <c>Total</c> mọi giao dịch cùng Folio (kể cả trang 100), và trạng thái đóng sổ (R-08-09-16).</summary>
/// <param name="FolioReservationRoomId">Phòng-đơn của Folio; trống = sổ quỹ chung.</param>
/// <param name="Balance">Số dư Folio.</param>
/// <param name="IsClosed">Folio đóng sổ: phòng-đơn thuộc nhóm Cuối; sổ quỹ chung khi đơn hoàn tất (DC-16).</param>
public sealed record FolioFolioBalance(int? FolioReservationRoomId, decimal Balance, bool IsClosed);
