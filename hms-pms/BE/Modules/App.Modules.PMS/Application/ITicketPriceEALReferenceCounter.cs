namespace App.Modules.PMS.Application;

/// <summary>
/// Hàm đếm tham chiếu DC-12 của phụ phí đến sớm / về muộn, gọi TRƯỚC mỗi lần xoá thật tiêu đề hoặc mốc (R-04-03-23). Giai đoạn 1 chưa bảng nào khai khoá ngoại logic tới hai bảng này nên bản mặc định
/// <see cref="NoTicketPriceEALReferenceCounter"/> trả rỗng; module nghiệp vụ sinh sau thêm tham chiếu thì thay bằng bản đếm thật (cùng giao diện).
/// </summary>
public interface ITicketPriceEALReferenceCounter
{
    /// <summary>Hàm làm gì: đếm bản ghi tham chiếu một tiêu đề. Tham số: <paramref name="headerId"/> — Id tiêu đề đã kiểm thuộc khách sạn đang mở; <paramref name="ct"/> — token huỷ. Trả về: các bảng có số đếm &gt; 0. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="headerId">Id tiêu đề.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số tham chiếu theo bảng.</returns>
    Task<IReadOnlyList<TicketPriceEALReferenceCount>> CountHeaderAsync(int headerId, CancellationToken ct = default);

    /// <summary>Hàm làm gì: đếm bản ghi tham chiếu một mốc. Tham số: <paramref name="itemId"/> — Id mốc; <paramref name="ct"/> — token huỷ. Trả về: các bảng có số đếm &gt; 0. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="itemId">Id mốc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số tham chiếu theo bảng.</returns>
    Task<IReadOnlyList<TicketPriceEALReferenceCount>> CountItemAsync(int itemId, CancellationToken ct = default);
}
