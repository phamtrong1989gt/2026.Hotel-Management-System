namespace App.Modules.PMS.Application;

/// <summary>
/// Tra giá giờ NỘI BỘ (phần giá giờ của khung nhìn VW-08, R-04-02-34…40) cho module đặt phòng và tính tiền — chỉ đọc, không API, không màn (dev chốt 2026-11-27). Gộp một cửa với giá ngày và phụ phí khi làm hai module đó.
/// </summary>
public interface IHourPriceLookup
{
    /// <summary>Hàm làm gì: trả giá giờ theo bảng hiện hành, hoặc lý do thiếu. Tham số: <paramref name="request"/>, <paramref name="ct"/>. Trả về: kết quả. Tác dụng phụ: chỉ đọc (R-04-02-39).</summary>
    /// <param name="request">Đầu vào.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Giá hoặc lý do.</returns>
    Task<HourPriceResult> LookupAsync(HourPriceRequest request, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: tra giá giờ của NHIỀU lời gọi trong một lượt; số truy vấn KHÔNG tăng theo số lời gọi (xem trước tiền phòng của cả khách sạn). Mỗi lời gọi cho đúng kết quả như <see cref="LookupAsync"/>; lời gọi sai chỉ hỏng kết quả của chính nó.
    /// Tham số: <paramref name="requests"/>, <paramref name="ct"/>. Trả về: kết quả theo ĐÚNG thứ tự lời gọi. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="requests">Các đầu vào (được trùng nhau, được rỗng).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả thứ i là của lời gọi thứ i.</returns>
    Task<IReadOnlyList<HourPriceResult>> LookupManyAsync(IReadOnlyList<HourPriceRequest> requests, CancellationToken ct = default);
}
