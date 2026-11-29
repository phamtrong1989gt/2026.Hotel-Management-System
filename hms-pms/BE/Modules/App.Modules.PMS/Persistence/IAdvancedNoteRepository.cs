using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="AdvancedNote"/> (ca B — Operational, gắn route; entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>, A-97: mọi hàm đọc / ghi chuẩn tự lọc theo khách sạn của vai trò, hàm THEO ID gặp bản ghi khách sạn khác ⇒ 403; KHÔNG khai đường đọc chéo khách sạn). Hàm đọc / ghi chuẩn (tìm phân trang, đếm, thêm, sửa, xoá) lấy từ <see cref="IEntityBaseRepository{T}"/>;
/// riêng việc gom đếm theo trạng thái cho hàng chip (Rule 16) cần truy vấn nên khai thêm <see cref="CountByStatusAsync"/>. Lọc Mã / Tên / Loại / Trạng thái do dịch vụ dựng bằng <c>SearchBuilder</c>.
/// </summary>
public interface IAdvancedNoteRepository : IEntityBaseRepository<AdvancedNote>, IRoutedRepository<IAdvancedNoteRepository>, ICrossHotelWriteRepository<AdvancedNote>
{
    /// <summary>
    /// Hàm làm gì: đếm số ghi chú nâng cao CỦA KHÁCH SẠN đang làm việc theo cờ <see cref="AdvancedNote.Status"/> bằng MỘT câu GROUP BY ở CSDL (nền của hàng chip trạng thái, Rule 16 — M1).
    /// Tham số: <paramref name="predicate"/> — điều kiện lọc đã dựng ở dịch vụ (Mã / Tên / Loại; KHÔNG chứa cột chip), nhận biểu thức nguyên thuỷ để Persistence không phụ thuộc Command của Application;
    /// <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «Status → số dòng» chỉ gồm nhóm CÓ dòng (nhóm trống do <c>StatusCountBuilder</c> điền 0). Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="predicate">Điều kiện lọc áp trước khi gom nhóm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số bản ghi theo cờ Sử dụng / Ngừng sử dụng.</returns>
    Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<AdvancedNote, bool>> predicate, CancellationToken ct = default);
}
