using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="Shift"/> (ca B — Operational, gắn route; entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>) — TỐI THIỂU, CHỈ ĐỌC ở module Danh mục ca (#25): đếm số ca làm việc đã chọn mỗi ca định nghĩa (R-10-09-12 / 13, DC-12).
/// Module #26 (Shift) sở hữu bảng và thêm hàm ghi; KHÔNG ghi cột nào của <c>Shift</c> ở đây (R-10-09-14).
/// </summary>
public interface IShiftRepository : IEntityBaseRepository<Shift>, IRoutedRepository<IShiftRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm số ca làm việc CÙNG khách sạn theo từng <c>ShiftDefinitionId</c> trong tập <paramref name="definitionIds"/> (kể cả ca đã đóng — R-10-09-12) bằng MỘT câu GROUP BY.
    /// Tham số: <paramref name="definitionIds"/> — Id các ca định nghĩa cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «ShiftDefinitionId → số ca» chỉ gồm Id CÓ ca làm việc (Id không có ⇒ không có khoá, coi là 0). Tác dụng phụ: một lần đọc CSDL (chỉ mục <c>IX_Shift_HotelId_ShiftDefinitionId</c>), không ghi; ngữ cảnh khách sạn rỗng ⇒ ném (fail-closed).
    /// </summary>
    /// <param name="definitionIds">Id các ca định nghĩa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số ca làm việc theo từng ca định nghĩa.</returns>
    Task<Dictionary<int, int>> CountByShiftDefinitionAsync(IReadOnlyCollection<int> definitionIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm số người dùng KHÁC NHAU có ít nhất một ca ở khách sạn đang làm việc bằng MỘT truy vấn <c>COUNT(DISTINCT UserId)</c> (không nạp ca) — dự phòng cho cảnh báo mềm «khách sạn ít người» khi lõi chưa cấp danh sách người dùng gán (R-10-06-18, A-108 điểm 4).
    /// Tham số: <paramref name="ct"/> — token huỷ. Trả về: số người dùng. Tác dụng phụ: một lần đọc CSDL; ngữ cảnh khách sạn rỗng ⇒ ném (fail-closed).
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số người dùng khác nhau có ca.</returns>
    Task<int> CountDistinctUsersAsync(CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: mã các người dùng có ít nhất một ca ở khách sạn đang làm việc (DISTINCT, không nạp ca) — nguồn cho ô lọc «Người dùng» / «Chủ ca».
    /// Tham số: <paramref name="ct"/> — token huỷ. Trả về: danh sách mã người dùng. Tác dụng phụ: một lần đọc CSDL; ngữ cảnh khách sạn rỗng ⇒ ném (fail-closed).
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mã người dùng có ca.</returns>
    Task<List<int>> GetUserIdsAsync(CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm ca CÙNG khách sạn theo trạng thái cho hàng chip của «Tất cả ca» bằng MỘT câu GROUP BY. Tham số: <paramref name="predicate"/> — điều kiện lọc (đã gồm mọi bộ lọc trừ trạng thái); <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «trạng thái → số ca» chỉ gồm trạng thái có ca. Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ ném (fail-closed).
    /// </summary>
    /// <param name="predicate">Điều kiện lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số ca theo trạng thái.</returns>
    Task<Dictionary<EShiftStatus, int>> CountByStatusAsync(Expression<Func<Shift, bool>> predicate, CancellationToken ct = default);

    /// <summary>Hàm làm gì: như <see cref="CountByShiftDefinitionAsync"/> nhưng CHỈ đếm ca làm việc chưa đóng (Đang mở / Chờ duyệt đóng) (A-241, cảnh báo khi Ngừng sử dụng). Tác dụng phụ: một lần đọc CSDL; ngữ cảnh khách sạn rỗng ⇒ ném.</summary>
    /// <param name="ids">Các Id cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số bản ghi theo từng Id có bản ghi.</returns>
    Task<Dictionary<int, int>> CountOpenByShiftDefinitionAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);
}
