namespace App.Modules.PMS.Application.HotelScope;

/// <summary>
/// Quyền XEM dữ liệu của khách sạn KHÁC (A-243; trước đó chỉ «Sao chép khách» kiểm — A-129 mục 3, VW-07). Một luật cho mọi chỗ đọc chéo CHỈ ĐỌC: danh sách đối tác, nhóm đối tác, khách hàng.
/// </summary>
public interface ICrossHotelAccess
{
    /// <summary>
    /// Hàm làm gì: tập khách sạn KHÁC mà người dùng được xem — đang Sử dụng, khác khách sạn của vai trò đang dùng, và người dùng có vai trò ở đơn vị của nó (<c>adm.UserRoleDepartment</c> ↔ <c>Hotel.DepartmentMappingId</c>).
    /// Tham số: <paramref name="ct"/> — token huỷ. Trả về: Id khách sạn (rỗng = không xem được khách sạn nào khác). Tác dụng phụ: chỉ đọc; đơn vị chưa gán khách sạn ⇒ ném như <c>RequireHotelIdAsync</c>.
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tập Id khách sạn.</returns>
    Task<HashSet<int>> ReadableHotelIdsAsync(CancellationToken ct = default);
}
