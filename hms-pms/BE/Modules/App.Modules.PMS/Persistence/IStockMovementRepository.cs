using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="StockMovement"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>) — bảng của MOD-12, ở module Warehouse CHỈ ĐỌC để đếm <c>StockMovement.WarehouseId</c> (R-02-16-12/14, DC-12; luật B1–B2). Không có dịch vụ / controller đi kèm ở đây;
/// MOD-12 dùng NGUYÊN repository này (không ghi đè phần đã có). Hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> có sẵn (đã lọc theo khách sạn của request); thêm MỘT hàm đếm gom nhóm cho đếm tham chiếu theo lô (M6 / BatchDelete / BatchDeactivate).
/// </summary>
public interface IStockMovementRepository : IEntityBaseRepository<StockMovement>, IRoutedRepository<IStockMovementRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm dòng sổ biến động kho theo từng kho bằng MỘT câu GROUP BY (nền của đếm tham chiếu một dòng và theo lô — R-02-16-12/14, DC-12), CHỈ trong khách sạn của request (repository có phạm vi).
    /// Tham số: <paramref name="warehouseIds"/> — các Id kho cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «WarehouseId → số dòng» chỉ gồm kho CÓ dòng. Tác dụng phụ: Một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="warehouseIds">Các Id kho cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng biến động kho theo từng Id kho có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByWarehouseAsync(IReadOnlyCollection<int> warehouseIds, CancellationToken ct = default);
}
