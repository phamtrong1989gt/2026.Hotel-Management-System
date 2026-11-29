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
}
