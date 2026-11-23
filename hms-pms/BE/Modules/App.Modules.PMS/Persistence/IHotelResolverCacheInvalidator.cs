namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cửa XOÁ bộ nhớ đệm của <see cref="HotelResolver"/> theo đơn vị — dịch vụ <c>HotelService</c> gọi SAU khi K77 ghi thành công (đơn vị mới được gán khách sạn) và khi đổi <c>Code</c> / <c>DepartmentMappingId</c> (đơn vị cũ VÀ mới) — PRD Hotel §9.14.
/// Tách khỏi <see cref="HotelResolver"/> để dịch vụ không phụ thuộc vào kiểu cài đặt cache.
/// </summary>
public interface IHotelResolverCacheInvalidator
{
    /// <summary>
    /// Hàm làm gì: xoá kết quả đã nhớ của MỘT đơn vị (kể cả kết quả «chưa gán khách sạn» = <c>null</c>) và chặn kết quả của lượt đọc ĐANG DỞ cho đơn vị đó bị ghi vào cache sau đó. Tham số: <paramref name="departmentId"/> — Id đơn vị (≤ 0 bị bỏ qua).
    /// Trả về: không. Tác dụng phụ: đổi bộ nhớ đệm trong tiến trình; các bản chạy khác của ứng dụng chỉ hết hạn theo TTL (≤ 5 phút — PRD 9.14, chấp nhận).
    /// </summary>
    /// <param name="departmentId">Id đơn vị cần xoá cache.</param>
    void Invalidate(int departmentId);
}
