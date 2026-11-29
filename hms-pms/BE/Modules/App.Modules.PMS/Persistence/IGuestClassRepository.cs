using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="GuestClass"/> (ca B — Operational, gắn route; entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>: mọi hàm đọc / ghi chuẩn của <see cref="IEntityBaseRepository{T}"/> tự lọc theo khách sạn của vai trò, hàm THEO ID gặp bản ghi khách sạn khác ⇒ 403 — A-84, A-97).
/// Khai thêm <see cref="ICrossHotelReadRepository{T}"/> — đường ĐỌC CHÉO khách sạn TƯỜNG MINH của H1 (<c>GetAllFromHotelAsync</c>) CHỈ để module Khách hàng hiện tên hạng và ô lọc Hạng khách của khách sạn đang xem ở chế độ CHỈ ĐỌC (R-03-03-16); mọi lệnh GHI KHÔNG đi đường này, màn quản trị hạng khách KHÔNG đọc chéo (R-01-02-17).
/// Riêng việc gom đếm theo trạng thái cho hàng chip (Rule 16) cần truy vấn nên khai thêm <see cref="CountByStatusAsync"/>. Lọc Mã / Tên / Trạng thái do dịch vụ dựng bằng <c>SearchBuilder</c>.
/// </summary>
public interface IGuestClassRepository :
    IEntityBaseRepository<GuestClass>,
    IRoutedRepository<IGuestClassRepository>,
    ICrossHotelReadRepository<GuestClass>,
    ICrossHotelWriteRepository<GuestClass>
{
    /// <summary>
    /// Hàm làm gì: đếm số hạng khách CỦA KHÁCH SẠN đang làm việc theo cờ <see cref="GuestClass.Status"/> bằng MỘT câu GROUP BY ở CSDL (nền của hàng chip trạng thái, Rule 16 — M1).
    /// Tham số: <paramref name="predicate"/> — điều kiện lọc đã dựng ở dịch vụ (Mã / Tên; KHÔNG chứa cột chip), nhận biểu thức nguyên thuỷ để Persistence không phụ thuộc Command của Application;
    /// <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «Status → số dòng» chỉ gồm nhóm CÓ dòng (nhóm trống do <c>StatusCountBuilder</c> điền 0). Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="predicate">Điều kiện lọc áp trước khi gom nhóm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số bản ghi theo cờ Sử dụng / Ngừng sử dụng.</returns>
    Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<GuestClass, bool>> predicate, CancellationToken ct = default);
}
