using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="StockCountLine"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>) — bảng của MOD-12, ở module Sản phẩm CHỈ ĐỌC để đếm <c>StockCountLine.ProductId</c> (R-02-11-6 / 19 / 20, DC-12; luật B1–B2). Không có dịch vụ / controller đi kèm ở đây;
/// MOD-12 dùng NGUYÊN repository này (không ghi đè phần đã có).
/// </summary>
public interface IStockCountLineRepository : IEntityBaseRepository<StockCountLine>, IRoutedRepository<IStockCountLineRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm dòng phiếu kiểm kê theo từng sản phẩm bằng MỘT câu GROUP BY, CHỈ trong khách sạn của request (repository có phạm vi). Tham số: <paramref name="productIds"/> — các Id sản phẩm cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «ProductId → số dòng» chỉ gồm sản phẩm CÓ dòng. Tác dụng phụ: một lần đọc CSDL, không ghi; danh sách rỗng ⇒ không truy vấn; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="productIds">Các Id sản phẩm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng theo từng Id sản phẩm có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByProductAsync(IReadOnlyCollection<int> productIds, CancellationToken ct = default);
}
