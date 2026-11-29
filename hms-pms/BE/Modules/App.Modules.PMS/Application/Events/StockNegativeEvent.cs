namespace App.Modules.PMS.Application.Events;

/// <summary>
/// EV-13 — «tồn kho âm» (BR-M12-013; F-12-07 R-12-07-11 / 22): phát qua <see cref="IEventPublisher"/> TRONG giao dịch ghi, SAU khi lưu dòng sổ kho và TRƯỚC commit, khi tồn của (kho của dòng, sản phẩm) tại ngày hệ thống nhỏ hơn 0.
/// KHÔNG gộp sự kiện (MOD-14 gộp theo kho, sản phẩm, ngày hệ thống — F-14-06). Chưa có bên nhận (A-100); đổi sang outbox của lõi khi A-55 xong không đổi chỗ gọi.
/// </summary>
/// <param name="HotelId">Khách sạn.</param>
/// <param name="ProductId">Sản phẩm.</param>
/// <param name="WarehouseId">Kho đang âm.</param>
/// <param name="CurrentStock">Tồn hiện tại của kho (nhỏ hơn 0).</param>
/// <param name="BusinessDate">Ngày hệ thống của dòng ghi.</param>
/// <param name="StockMovementId">Dòng sổ kho vừa ghi làm phát sự kiện.</param>
public sealed record StockNegativeEvent(int HotelId, int ProductId, int WarehouseId, decimal CurrentStock, DateTime BusinessDate, int StockMovementId);
