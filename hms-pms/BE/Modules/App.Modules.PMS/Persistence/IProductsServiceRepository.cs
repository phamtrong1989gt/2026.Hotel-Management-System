using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="ProductsService"/> — bảng của F-02-11 (liên kết sản phẩm ↔ dịch vụ), ở module Dịch vụ dùng để ĐẾM (khoá <c>BillType</c>, nhãn «Chưa gắn sản phẩm») và XOÁ cùng dịch vụ (R-02-10-19/20/37). Không có dịch vụ / controller đi kèm ở đây;
/// module Sản phẩm dùng NGUYÊN repository này (không ghi đè phần đã có). Bảng KHÔNG có <c>HotelId</c> ⇒ repository thường; người gọi PHẢI nạp dịch vụ qua repository có phạm vi TRƯỚC.
/// </summary>
public interface IProductsServiceRepository : IEntityBaseRepository<ProductsService>, IRoutedRepository<IProductsServiceRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm số sản phẩm liên kết theo từng dịch vụ bằng MỘT câu GROUP BY (nền của khoá <c>BillType</c> 1 → 0 và nhãn «Chưa gắn sản phẩm» — R-02-10-19/20).
    /// Tham số: <paramref name="serviceIds"/> — các Id dịch vụ (đã được nạp bằng repository có phạm vi); <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «ServiceId → số sản phẩm» chỉ gồm dịch vụ CÓ liên kết. Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="serviceIds">Các Id dịch vụ cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số sản phẩm liên kết theo từng Id dịch vụ.</returns>
    Task<Dictionary<int, int>> CountByServiceAsync(IReadOnlyCollection<int> serviceIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: nạp (theo dõi) các dòng liên kết của MỘT dịch vụ để người gọi xoá cùng dịch vụ trong giao dịch xoá thật (R-02-10-37).
    /// Tham số: <paramref name="serviceId"/> — Id dịch vụ (đã được nạp bằng repository có phạm vi); <paramref name="ct"/> — token huỷ.
    /// Trả về: danh sách dòng liên kết đang theo dõi. Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="serviceId">Id dịch vụ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các dòng liên kết của dịch vụ.</returns>
    Task<List<ProductsService>> GetTrackedByServiceAsync(int serviceId, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: nạp (theo dõi) các dòng liên kết của MỘT TẬP dịch vụ bằng MỘT truy vấn — xoá hàng loạt không phải truy vấn mỗi dòng (R-02-10-37).
    /// Tham số: <paramref name="serviceIds"/> — các Id dịch vụ (đã được nạp bằng repository có phạm vi); <paramref name="ct"/> — token huỷ. Trả về: các dòng liên kết đang theo dõi. Tác dụng phụ: một lần đọc CSDL, không ghi; danh sách Id rỗng ⇒ không truy vấn.
    /// </summary>
    /// <param name="serviceIds">Các Id dịch vụ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các dòng liên kết của những dịch vụ đó.</returns>
    Task<List<ProductsService>> GetTrackedByServicesAsync(IReadOnlyCollection<int> serviceIds, CancellationToken ct = default);
}
