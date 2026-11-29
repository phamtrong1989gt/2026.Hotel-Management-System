using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="StockTransfer"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>) — bảng của MOD-12, ở module Warehouse CHỈ ĐỌC để đếm <c>StockTransfer.FromWarehouseId</c> + <c>StockTransfer.ToWarehouseId</c> (HAI cột kho — R-02-16-12/14, DC-12; luật B1–B2).
/// Không có dịch vụ / controller đi kèm ở đây; MOD-12 dùng NGUYÊN repository này (không ghi đè phần đã có). Hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> có sẵn (đã lọc theo khách sạn của request); thêm MỘT hàm đếm theo HÀNG cho cả hai cột kho.
/// </summary>
public interface IStockTransferRepository : IEntityBaseRepository<StockTransfer>, IRoutedRepository<IStockTransferRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm phiếu chuyển kho theo từng kho, tính theo HÀNG — một phiếu có <c>FromWarehouseId</c> HOẶC <c>ToWarehouseId</c> bằng Id kho thì tính MỘT cho kho đó (phiếu có cả hai bằng nhau — không xảy ra nhờ <c>CK_StockTransfer_Warehouses</c> — cũng không bị đếm hai lần);
    /// CHỈ trong khách sạn của request (repository có phạm vi). Tham số: <paramref name="warehouseIds"/> — các Id kho cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «WarehouseId → số phiếu» chỉ gồm kho CÓ phiếu. Tác dụng phụ: hai lần đọc CSDL (mỗi cột kho một GROUP BY), không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="warehouseIds">Các Id kho cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số phiếu chuyển kho theo từng Id kho có tham chiếu (kho là nguồn HOẶC đích).</returns>
    Task<Dictionary<int, int>> CountByWarehouseAsync(IReadOnlyCollection<int> warehouseIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm phiếu chuyển kho theo từng sản phẩm bằng MỘT câu GROUP BY (đếm tham chiếu DC-12 của Sản phẩm — R-02-11-6 / 19 / 20, module Product), CHỈ trong khách sạn của request (repository có phạm vi).
    /// Tham số: <paramref name="productIds"/> — các Id sản phẩm cần đếm; <paramref name="ct"/> — token huỷ. Trả về: từ điển «ProductId → số dòng» chỉ gồm sản phẩm CÓ dòng.
    /// Tác dụng phụ: một lần đọc CSDL, không ghi; danh sách rỗng ⇒ không truy vấn; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="productIds">Các Id sản phẩm cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng theo từng Id sản phẩm có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByProductAsync(IReadOnlyCollection<int> productIds, CancellationToken ct = default);
}
