namespace App.Modules.PMS.Domain.HotelScope;

/// <summary>
/// Đổi ĐƠN VỊ (<c>DepartmentId</c> lấy từ header <c>RoleCode</c> của request — lõi <c>ICurrentUserService.DepartmentId</c>) thành KHÁCH SẠN (<c>Hotel.Id</c>) — A-83 (thay A-82 mục 1 và 7):
/// <c>HotelId</c> = <c>Hotel.Id</c> của hàng có <c>Hotel.DepartmentMappingId</c> = <c>DepartmentId</c> (<c>DepartmentMappingId</c> là Id của đơn vị ở bản đồng bộ <c>adm.Department</c>).
/// <para>Bản THẬT do module <c>Hotel</c> (#7, chưa sinh) cài bằng cách đọc <c>Hotel.DepartmentMappingId</c>; tới lúc đó H1 đăng ký bản mặc định <c>NotConfiguredHotelResolver</c> (luôn trả <c>null</c> ⇒ repository có phạm vi bị CHẶN).
/// <c>HotelContext</c> nhớ kết quả trong phạm vi request (gọi MỘT lần); <c>HotelScopeViolationFilter</c> gọi <c>PrefetchAsync</c> ở ĐẦU mỗi action có <c>RoleCode</c> (bất đồng bộ, trước khi EF cần — chỉ đơn vị &gt; 0 mà tài khoản giữ vai trò mới tới đây).</para>
/// <para><b>Ràng buộc cho bản THẬT (module Hotel #7):</b> KHÔNG được dùng <c>OperationalContext</c> của request, và KHÔNG được đụng entity có phạm vi (<c>IHotelScoped</c> / <c>ISharedOrHotelScoped</c>) — đọc <c>Hotel.DepartmentMappingId</c>
/// bằng kết nối / <c>DbContext</c> RIÊNG (hoặc bảng không có phạm vi), nếu không sẽ lồng bộ lọc vào chính việc phân giải bộ lọc (vòng lặp) hoặc «second operation» trên context đang dùng. Nên cache theo đơn vị (hàm chạy ở mọi request mang <c>RoleCode</c>).</para>
/// </summary>
public interface IHotelResolver
{
    /// <summary>
    /// Hàm làm gì: tìm khách sạn ứng với đơn vị. Tham số: <paramref name="departmentId"/> — Id đơn vị (&gt; 0); <paramref name="cancellationToken"/> — token huỷ.
    /// Trả về: <c>Hotel.Id</c>, hoặc <c>null</c> khi đơn vị CHƯA được ánh xạ tới khách sạn nào. Tác dụng phụ: bản thật đọc CSDL, không ghi.
    /// </summary>
    /// <param name="departmentId">Id đơn vị của vai trò đang dùng.</param>
    /// <param name="cancellationToken">Mã thông báo huỷ.</param>
    /// <returns>Id khách sạn hoặc <c>null</c>.</returns>
    Task<int?> ResolveHotelIdAsync(int departmentId, CancellationToken cancellationToken = default);
}
