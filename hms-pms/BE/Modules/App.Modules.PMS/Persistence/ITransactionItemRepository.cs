using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="TransactionItem"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>) — bảng của MOD-08, ở module Warehouse CHỈ ĐỌC để đếm <c>TransactionItem.WarehouseId</c> (R-02-16-12/14, DC-12; luật B1–B2). Không có dịch vụ / controller đi kèm ở đây;
/// MOD-08 dùng NGUYÊN repository này (không ghi đè phần đã có). Hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> có sẵn (đã lọc theo khách sạn của request); thêm MỘT hàm đếm gom nhóm cho đếm tham chiếu theo lô (M6 / BatchDelete / BatchDeactivate).
/// </summary>
public interface ITransactionItemRepository : IEntityBaseRepository<TransactionItem>, IRoutedRepository<ITransactionItemRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm dòng chi tiết sản phẩm của giao dịch theo từng kho bằng MỘT câu GROUP BY (nền của đếm tham chiếu một dòng và theo lô — R-02-16-12/14, DC-12), CHỈ trong khách sạn của request (repository có phạm vi); hàng <c>WarehouseId</c> NULL không tính.
    /// Tham số: <paramref name="warehouseIds"/> — các Id kho cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «WarehouseId → số dòng» chỉ gồm kho CÓ dòng. Tác dụng phụ: Một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="warehouseIds">Các Id kho cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng giao dịch theo từng Id kho có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByWarehouseAsync(IReadOnlyCollection<int> warehouseIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm dòng chi tiết sản phẩm của giao dịch theo từng sản phẩm bằng MỘT câu GROUP BY (đếm tham chiếu DC-12 của Sản phẩm — R-02-11-6 / 19 / 20, module Product), CHỈ trong khách sạn của request (repository có phạm vi).
    /// Tham số: <paramref name="productIds"/> — các Id sản phẩm cần đếm; <paramref name="ct"/> — token huỷ. Trả về: từ điển «ProductId → số dòng» chỉ gồm sản phẩm CÓ dòng.
    /// Tác dụng phụ: một lần đọc CSDL, không ghi; danh sách rỗng ⇒ không truy vấn; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="productIds">Các Id sản phẩm cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng theo từng Id sản phẩm có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByProductAsync(IReadOnlyCollection<int> productIds, CancellationToken ct = default);

    /// <summary>Hàm làm gì: như <see cref="CountByProductAsync"/> nhưng CHỈ đếm dòng bán nằm ở đơn đang mở (Booked / In-house) (A-241, cảnh báo khi Ngừng sử dụng). Tác dụng phụ: một lần đọc CSDL; ngữ cảnh khách sạn rỗng ⇒ ném.</summary>
    /// <param name="ids">Các Id cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số bản ghi theo từng Id có bản ghi.</returns>
    Task<Dictionary<int, int>> CountOpenByProductAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);
}
