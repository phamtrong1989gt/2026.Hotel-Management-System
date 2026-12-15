using System.Linq.Expressions;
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

    /// <summary>
    /// Hàm làm gì: đếm dòng sổ biến động kho theo từng sản phẩm bằng MỘT câu GROUP BY (đếm tham chiếu DC-12 của Sản phẩm — R-02-11-6 / 19 / 20, module Product), CHỈ trong khách sạn của request (repository có phạm vi).
    /// Tham số: <paramref name="productIds"/> — các Id sản phẩm cần đếm; <paramref name="ct"/> — token huỷ. Trả về: từ điển «ProductId → số dòng» chỉ gồm sản phẩm CÓ dòng.
    /// Tác dụng phụ: một lần đọc CSDL, không ghi; danh sách rỗng ⇒ không truy vấn; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="productIds">Các Id sản phẩm cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng theo từng Id sản phẩm có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByProductAsync(IReadOnlyCollection<int> productIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: tồn của MỘT sản phẩm theo từng kho tại một ngày (LF-M12-02: Σ Nhập − Σ Xuất + Σ Điều chỉnh có dấu, chỉ dòng có <c>Date</c> ≤ ngày đó) bằng MỘT câu GROUP BY, CHỈ trong khách sạn của request.
    /// Tham số: <paramref name="productId"/> — sản phẩm; <paramref name="warehouseIds"/> — các kho; <paramref name="asOf"/> — ngày tính (bỏ phần giờ); <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «WarehouseId → tồn» chỉ gồm kho CÓ dòng (kho không có dòng ⇒ tồn 0). Tác dụng phụ: một lần đọc CSDL, không ghi; danh sách kho rỗng ⇒ không truy vấn; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c>.
    /// </summary>
    /// <param name="productId">Sản phẩm.</param>
    /// <param name="warehouseIds">Các kho cần tính.</param>
    /// <param name="asOf">Ngày tính tồn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tồn theo kho.</returns>
    Task<Dictionary<int, decimal>> GetStockByWarehouseAsync(int productId, IReadOnlyCollection<int> warehouseIds, DateTime asOf, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: tổng tồn (VW-13 — F-12-01 R-12-01-3 / 11 / 16) của MỌI sản phẩm CÓ dòng, theo sản phẩm (cộng các kho) hoặc theo cặp (kho, sản phẩm), bằng MỘT câu GROUP BY, CHỈ trong khách sạn của request (module #38).
    /// Tham số: <paramref name="warehouseIds"/> — các kho (rỗng / null = mọi kho); <paramref name="asOf"/> — ngày tra (null = mọi dòng, khi khách sạn chưa có ngày hệ thống — R-12-01-9); <paramref name="byWarehouse"/> — tách theo kho; <paramref name="ct"/> — token huỷ.
    /// Trả về: danh sách <see cref="StockTotalRow"/> chỉ gồm khoá CÓ dòng (<c>WarehouseId</c> null khi cộng các kho). Tác dụng phụ: một lần đọc CSDL, không ghi, không khoá; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c>.
    /// </summary>
    /// <param name="warehouseIds">Các kho cần cộng (rỗng = mọi kho).</param>
    /// <param name="asOf">Ngày tra (null = mọi dòng).</param>
    /// <param name="byWarehouse">Tách theo kho.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tổng tồn theo khoá.</returns>
    Task<List<StockTotalRow>> GetStockTotalsAsync(IReadOnlyCollection<int>? warehouseIds, DateTime? asOf, bool byWarehouse, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: tồn của NHIỀU sản phẩm ở MỘT kho tại một ngày (LF-M12-02: Σ Nhập − Σ Xuất + Σ Điều chỉnh có dấu, chỉ dòng có <c>Date</c> ≤ ngày đó) bằng MỘT câu GROUP BY — phiếu nhập kho (F-12-03) tính tồn sau của MỌI sản phẩm trong phiếu, không hỏi từng sản phẩm một.
    /// Tham số: <paramref name="productIds"/> — các sản phẩm; <paramref name="warehouseId"/> — kho; <paramref name="asOf"/> — ngày tính (bỏ phần giờ); <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «ProductId → tồn» chỉ gồm sản phẩm CÓ dòng ở kho đó (không có ⇒ tồn 0). Tác dụng phụ: một lần đọc CSDL, không ghi; danh sách rỗng ⇒ không truy vấn; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c>.
    /// </summary>
    /// <param name="productIds">Các sản phẩm cần tính.</param>
    /// <param name="warehouseId">Kho.</param>
    /// <param name="asOf">Ngày tính tồn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tồn theo sản phẩm.</returns>
    Task<Dictionary<int, decimal>> GetStockByProductsAsync(IReadOnlyCollection<int> productIds, int warehouseId, DateTime asOf, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm dòng sổ theo NƠI GHI (tự sinh, có phiếu chuyển, có phiếu nhập, Loại) bằng MỘT câu GROUP BY (hàng chip Nghiệp vụ của sổ biến động — R-12-02-27), CHỈ trong khách sạn của request.
    /// Tham số: <paramref name="predicate"/> — bộ lọc sổ (không gồm nhóm Nghiệp vụ); <paramref name="ct"/> — token huỷ. Trả về: số dòng theo khoá chỉ gồm khoá CÓ dòng. Tác dụng phụ: một lần đọc, không ghi.
    /// </summary>
    /// <param name="predicate">Bộ lọc sổ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng theo (tự sinh, chuyển kho, phiếu nhập, Loại).</returns>
    Task<Dictionary<(bool IsAuto, bool IsTransfer, bool IsReceipt, EStockMovementType Type), int>> CountByOriginAsync(Expression<Func<StockMovement, bool>> predicate, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: các người ghi đã có dòng sổ (ô lọc «Người ghi» nạp sẵn), lọc trùng ở CSDL, CHỈ trong khách sạn của request.
    /// Tham số: <paramref name="ct"/> — token huỷ. Trả về: Id người ghi tăng dần (0 = Hệ thống). Tác dụng phụ: một lần đọc, không ghi.
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Id người ghi.</returns>
    Task<List<int>> GetCreatorIdsAsync(CancellationToken ct = default);
}
