using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="Partner"/> — bảng của MOD-03 F02 (module #19 sẽ sở hữu); ở module PartnerGroup (#18) CHỈ ĐỌC để đếm <c>Partner.PartnerGroupId</c> (R-03-01-13, DC-12; luật B1–B2). Entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>
/// (hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> đã lọc theo khách sạn của request). Module #19 dùng NGUYÊN repository này (không ghi đè phần đã có).
/// </summary>
public interface IPartnerRepository : IEntityBaseRepository<Partner>, IRoutedRepository<IPartnerRepository>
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
}
