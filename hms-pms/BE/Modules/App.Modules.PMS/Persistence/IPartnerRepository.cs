using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="Partner"/> — bảng của MOD-03 F02, module #19 Partner sở hữu (thêm đọc chéo CHỈ-ĐỌC R-03-02-2 và đếm theo trạng thái); module PartnerGroup (#18) đọc để đếm <c>Partner.PartnerGroupId</c> (R-03-01-13, DC-12; luật B1–B2). Entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>
/// (hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> đã lọc theo khách sạn của request). KHÔNG ghi đè phần đã có.
/// </summary>
public interface IPartnerRepository : IEntityBaseRepository<Partner>, IRoutedRepository<IPartnerRepository>, ICrossHotelReadRepository<Partner>, ICrossHotelWriteRepository<Partner>
{
    /// <summary>
    /// Hàm làm gì: đếm đối tác (mọi trạng thái) theo từng nhóm đối tác bằng MỘT câu GROUP BY trên <c>PartnerGroupId</c> (nền của đếm tham chiếu khi xoá nhóm — R-03-01-13, DC-12).
    /// Tham số: <paramref name="partnerGroupIds"/> — các Id nhóm đối tác cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «PartnerGroupId → số đối tác» chỉ gồm nhóm CÓ đối tác. Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="partnerGroupIds">Các Id nhóm đối tác cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đối tác theo từng Id nhóm có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByPartnerGroupAsync(IReadOnlyCollection<int> partnerGroupIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm đối tác theo cờ Trạng thái cho hàng chip của lưới (module #19, api.yaml <c>Count</c>), sau cùng bộ lọc với SearchPaged.
    /// Tham số: <paramref name="predicate"/> — điều kiện lọc; <paramref name="ct"/> — token huỷ. Trả về: «Status → số» chỉ gồm nhóm có bản ghi. Tác dụng phụ: một lần đọc có phạm vi khách sạn.
    /// </summary>
    /// <param name="predicate">Điều kiện lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đối tác theo trạng thái.</returns>
    Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<Partner, bool>> predicate, CancellationToken ct = default);
}
