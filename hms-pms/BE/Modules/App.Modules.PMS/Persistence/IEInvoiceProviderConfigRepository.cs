using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="EInvoiceProviderConfig"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>). Hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> dùng cho đường GHI (nạp theo dõi giải mã khoá);
/// ba hàm đọc chiếu <see cref="EInvoiceProviderConfigRow"/> KHÔNG đụng giá trị khoá.
/// </summary>
public interface IEInvoiceProviderConfigRepository : IEntityBaseRepository<EInvoiceProviderConfig>, IRoutedRepository<IEInvoiceProviderConfigRepository>
{
    /// <summary>
    /// Hàm làm gì: một trang dòng cấu hình của khách sạn, <c>EffectiveFrom</c> giảm dần rồi <c>Id</c> giảm dần (R-09-04-40). Tham số: <paramref name="pageIndex"/> — trang (từ 1); <paramref name="pageSize"/> — cỡ trang đã kẹp; <paramref name="ct"/> — token huỷ.
    /// Trả về: các dòng + tổng số. Tác dụng phụ: hai lần đọc, không giải mã.
    /// </summary>
    /// <param name="pageIndex">Trang.</param>
    /// <param name="pageSize">Cỡ trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng và tổng.</returns>
    Task<(List<EInvoiceProviderConfigRow> Rows, int Total)> GetPageAsync(int pageIndex, int pageSize, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: MỌI dòng cấu hình của khách sạn (số dòng rất ít) — nền của kiểm khoảng hiệu lực và đầu trang; đọc trong giao dịch Serializable thì giữ khoá khoảng. Tham số: <paramref name="ct"/> — token huỷ. Trả về: các dòng (không giải mã). Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mọi dòng.</returns>
    Task<List<EInvoiceProviderConfigRow>> GetRowsAsync(CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: một dòng theo Id (chiếu không khoá). Tham số: <paramref name="id"/> — Id; <paramref name="ct"/> — token huỷ. Trả về: dòng hoặc <c>null</c> khi không có; bản ghi khách sạn khác ⇒ ném 403. Tác dụng phụ: đọc, không giải mã.
    /// </summary>
    /// <param name="id">Id.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng hoặc null.</returns>
    Task<EInvoiceProviderConfigRow?> GetRowAsync(int id, CancellationToken ct = default);
}
