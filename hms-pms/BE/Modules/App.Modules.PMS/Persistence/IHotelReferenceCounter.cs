namespace App.Modules.PMS.Persistence;

/// <summary>
/// Bộ đọc ĐẾM tham chiếu DC-12 của khách sạn (R-02-01-37, PRD Hotel GAP G4 / QP-5): đếm theo <c>HotelId</c> trên MỌI bảng ở <see cref="HotelReferenceTables"/>, bằng kết nối RIÊNG (như <see cref="HotelResolver"/>) — NGOÀI bộ lọc phạm vi của H1
/// (dịch vụ không được <c>IgnoreQueryFilters</c> / SQL thô). CHỈ trả số đếm theo bảng, không lộ dữ liệu của bảng.
/// </summary>
public interface IHotelReferenceCounter
{
    /// <summary>
    /// Hàm làm gì: đếm số bản ghi tham chiếu một khách sạn theo từng bảng. Tham số: <paramref name="hotelId"/> — Id khách sạn đang xét; <paramref name="cancellationToken"/> — token huỷ.
    /// Trả về: CHỈ bảng có số đếm &gt; 0, sắp theo tên bảng. Tác dụng phụ: MỘT lượt đọc CSDL (một câu <c>UNION ALL</c> trên kết nối riêng), không ghi.
    /// <para>Ném <see cref="HotelReferenceCountException"/> khi không đếm được (lỗi hạ tầng hoặc thiếu bảng) — KHÔNG trả danh sách một phần.</para>
    /// </summary>
    /// <param name="hotelId">Id khách sạn.</param>
    /// <param name="cancellationToken">Mã thông báo huỷ.</param>
    /// <returns>Số bản ghi tham chiếu theo từng bảng (chỉ bảng &gt; 0).</returns>
    Task<IReadOnlyList<HotelReferenceCount>> CountAsync(int hotelId, CancellationToken cancellationToken = default);
}
