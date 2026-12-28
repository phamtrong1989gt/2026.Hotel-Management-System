namespace App.Modules.PMS.Persistence;

/// <summary>
/// Không đếm được tham chiếu DC-12 của khách sạn (lỗi hạ tầng, hoặc MỘT trong các bảng của <see cref="HotelReferenceTables"/> chưa có trong CSDL thật) — NÉM ra chứ KHÔNG nuốt / bỏ qua bảng thiếu (fail-closed: không đếm được thì KHÔNG cho Ngừng sử dụng;
/// PRD Hotel 9.9, dev: «thiếu bảng trong CSDL thật ⇒ không nuốt lỗi im lặng»). <see cref="Exception.InnerException"/> là lỗi gốc của CSDL (thường nêu đúng tên bảng thiếu).
/// </summary>
public sealed class HotelReferenceCountException : Exception
{
    /// <summary>
    /// Hàm làm gì: tạo ngoại lệ. Tham số: <paramref name="hotelId"/> — khách sạn đang đếm; <paramref name="inner"/> — lỗi gốc. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="hotelId">Khách sạn đang đếm.</param>
    /// <param name="inner">Lỗi gốc của CSDL.</param>
    public HotelReferenceCountException(int hotelId, Exception inner)
        : base($"Không đếm được số bản ghi tham chiếu của khách sạn #{hotelId} ({inner.GetType().Name}); có thể một bảng trong danh sách DC-12 chưa có trong CSDL.", inner)
    {
        HotelId = hotelId;
    }

    /// <summary>Khách sạn đang đếm khi lỗi.</summary>
    public int HotelId { get; }
}
