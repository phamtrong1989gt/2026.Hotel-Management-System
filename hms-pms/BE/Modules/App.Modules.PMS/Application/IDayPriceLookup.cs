namespace App.Modules.PMS.Application;

/// <summary>
/// VW-08 phần giá ngày — cách module khác (đặt phòng, folio, kênh bán) đọc giá theo ngày (R-04-01-40). Dịch vụ NỘI BỘ, không API (F-04-01, A-98). Chỉ đọc; không thay giá thiếu bằng giá khác (R-04-01-6).
/// </summary>
public interface IDayPriceLookup
{
    /// <summary>
    /// Hàm làm gì: tra giá một đêm của (khách sạn, loại phòng, nhóm nguồn khách, ngày) (R-04-01-41). Tham số: <paramref name="query"/> — đầu vào; <paramref name="ct"/> — token huỷ.
    /// Trả về: giá hoặc lý do thiếu giá, hoặc từ chối lời gọi. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="query">Đầu vào.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả tra.</returns>
    Task<DayPriceLookupResult> GetDayPriceAsync(DayPriceQuery query, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: tra giá nhiều loại phòng trong khoảng ≤ 720 ngày (R-04-01-42…44). Tham số: <paramref name="query"/> — đầu vào; <paramref name="ct"/> — token huỷ.
    /// Trả về: mọi cặp (loại phòng, ngày) hoặc từ chối cả lời gọi. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="query">Đầu vào.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả tra.</returns>
    Task<DayPriceRangeResult> GetDayPriceRangeAsync(DayPriceRangeQuery query, CancellationToken ct = default);
}
