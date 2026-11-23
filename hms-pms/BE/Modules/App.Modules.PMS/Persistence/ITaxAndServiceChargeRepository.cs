using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="TaxAndServiceCharge"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>; chỉ model + repository, KHÔNG controller / dịch vụ / DTO). Khai thêm hai đường tường minh của H1:
/// <see cref="ICrossHotelWriteRepository{T}"/> (K77 ghi ba mức mặc định cho khách sạn MỚI bằng <c>AddForNewHotelAsync</c> — H1b, R-02-01-31) và <see cref="ICrossHotelReadRepository{T}"/> (hai ô mức mặc định đọc các dòng của khách sạn ĐANG MỞ,
/// có thể khác khách sạn của vai trò — R-02-01-45). Người gọi <c>AddForNewHotelAsync</c> DUY NHẤT là <c>Application/HotelService.cs</c> (gate <c>HotelScopeArchitectureTests</c>).
/// </summary>
public interface ITaxAndServiceChargeRepository :
    IEntityBaseRepository<TaxAndServiceCharge>,
    IRoutedRepository<ITaxAndServiceChargeRepository>,
    ICrossHotelReadRepository<TaxAndServiceCharge>,
    ICrossHotelWriteRepository<TaxAndServiceCharge>
{
    /// <summary>
    /// Hàm làm gì: đếm mức theo trạng thái (Sử dụng / Ngừng sử dụng) cho hàng chip của lưới Mức thuế phí (F-02-13) — MỘT truy vấn GROUP BY trong khách sạn đang làm việc (bộ lọc phạm vi của repository).
    /// Tham số: <paramref name="predicate"/> — điều kiện lọc (cùng điều kiện với SearchPaged, đã bỏ cột chip); <paramref name="ct"/> — mã thông báo huỷ. Trả về: số đếm theo <c>Status</c> (nhóm trống không có khoá). Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="predicate">Điều kiện lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số mức theo trạng thái.</returns>
    Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<TaxAndServiceCharge, bool>> predicate, CancellationToken ct = default);
}
