using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="StockReceipt"/> (phiếu nhập kho — MOD-12 · F-12-03, A-197; entity THEO KHÁCH SẠN, kế thừa <c>HotelScopedRepository</c>). Mọi hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> đã lọc theo khách sạn của request;
/// khoá hàng TX-13 dùng LẠI <see cref="IStockTransferRowLock"/> (một chỗ SQL khoá — không thêm câu khoá mới).
/// </summary>
public interface IStockReceiptRepository : IEntityBaseRepository<StockReceipt>, IRoutedRepository<IStockReceiptRepository>
{
    /// <summary>
    /// Hàm làm gì: các tài khoản đã LẬP hoặc HUỶ ít nhất một phiếu của khách sạn (DISTINCT ở CSDL, không kéo cột người của mọi phiếu về bộ nhớ). Trả về: Id người dùng tăng dần (0 = Hệ thống). Tác dụng phụ: không.
    /// </summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Danh sách Id người dùng, không trùng.</returns>
    Task<List<int>> DistinctUserIdsAsync(CancellationToken ct = default);

    /// <summary>Hàm làm gì: số phiếu nhập (mọi trạng thái) theo kho — bộ đếm «kho đang được dùng» (A-238, K1-9). Trả về: WarehouseId → số phiếu. Tác dụng phụ: không.</summary>
    /// <param name="warehouseIds">Các Id kho.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Số phiếu theo kho.</returns>
    Task<Dictionary<int, int>> CountByWarehouseAsync(IReadOnlyCollection<int> warehouseIds, CancellationToken ct = default);
}
