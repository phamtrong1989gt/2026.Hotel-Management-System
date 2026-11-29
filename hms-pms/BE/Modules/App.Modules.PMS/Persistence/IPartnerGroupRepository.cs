using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="PartnerGroup"/> (ca B — Operational, gắn route; entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>: mọi hàm đọc / ghi chuẩn của <see cref="IEntityBaseRepository{T}"/> tự lọc theo khách sạn của vai trò, hàm THEO ID gặp bản ghi khách sạn khác ⇒ 403).
/// Khai thêm <see cref="ICrossHotelReadRepository{T}"/> — đường ĐỌC CHÉO khách sạn TƯỜNG MINH của H1 (<c>GetAllFromHotelAsync</c>) CHỈ để ô lọc Khách sạn xem nhóm của khách sạn khác ở chế độ CHỈ ĐỌC (R-03-01-2; A-93 mục 1); mọi lệnh GHI KHÔNG đi đường này.
/// Riêng việc gom đếm theo trạng thái cho hàng chip (Rule 16) cần truy vấn nên khai thêm <see cref="CountByStatusAsync"/>. Lọc Mã / Tên / Nhóm OTA / Trạng thái do dịch vụ dựng bằng <c>SearchBuilder</c>.
/// </summary>
public interface IPartnerGroupRepository :
    IEntityBaseRepository<PartnerGroup>,
    IRoutedRepository<IPartnerGroupRepository>,
    ICrossHotelReadRepository<PartnerGroup>,
    ICrossHotelWriteRepository<PartnerGroup>
{
    /// <summary>
    /// Hàm làm gì: đếm số nhóm CỦA KHÁCH SẠN đang làm việc theo cờ <see cref="PartnerGroup.Status"/> bằng MỘT câu GROUP BY ở CSDL (nền của hàng chip trạng thái, Rule 16).
    /// Tham số: <paramref name="predicate"/> — điều kiện lọc đã dựng ở dịch vụ (Mã / Tên / Nhóm OTA; KHÔNG chứa cột chip); <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «Status → số dòng» chỉ gồm nhóm CÓ dòng (nhóm trống do <c>StatusCountBuilder</c> điền 0). Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c>.
    /// </summary>
    /// <param name="predicate">Điều kiện lọc áp trước khi gom nhóm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số bản ghi theo cờ Sử dụng / Ngừng sử dụng.</returns>
    Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<PartnerGroup, bool>> predicate, CancellationToken ct = default);
}
