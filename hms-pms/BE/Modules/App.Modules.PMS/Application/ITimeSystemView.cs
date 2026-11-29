using App.Modules.PMS.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// VW-01 — cửa ĐỌC ngày hệ thống mà MOD-11 công bố cho module khác (F-11-01 R-11-01-18, 19; interface do module chủ dữ liệu công bố, gọi qua DI — A-08). Module khác KHÔNG đọc bảng <c>TimeSystem</c> trực tiếp cho nghiệp vụ mới.
/// Chỉ khách sạn của vai trò đang dùng (H1; R-11-01-16) [AI-PROPOSED: chưa nơi nào cần đọc khách sạn khác]. Chỉ công bố ngày — việc lấy khoá chia sẻ và so <c>ExpectedDate</c> là của module chủ lệnh ghi (R-11-01-19…21).
/// </summary>
public interface ITimeSystemView
{
    /// <summary>
    /// Hàm làm gì: đọc dòng VW-01 của khách sạn đang làm việc. Tham số: <paramref name="ct"/> — token huỷ. Trả về: (<c>HotelId</c>, <c>Date</c>), hoặc <c>null</c> khi khách sạn chưa có ngày hệ thống (R-11-01-17).
    /// Tác dụng phụ: đọc CSDL, không ghi, không khoá; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng VW-01 hoặc <c>null</c>.</returns>
    Task<TimeSystemViewDTO?> GetAsync(CancellationToken ct = default);
}
