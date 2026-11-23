using App.Modules.PMS.Domain.HotelScope;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hàm dùng chung của MODULE cho dịch vụ cần «khách sạn của vai trò» (Dịch vụ · Gán dịch vụ cấu hình): một nơi duy nhất lấy Id khách sạn từ <see cref="IHotelContext"/> theo kiểu fail-closed,
/// thay cho hai bản chép y hệt. Không đụng lõi / module khác.
/// </summary>
public static class HotelContextExtensions
{
    /// <summary>
    /// Hàm làm gì: lấy khách sạn của vai trò từ ngữ cảnh request; đơn vị chưa gán khách sạn ⇒ fail-closed.
    /// Tham số: <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request; <paramref name="ct"/> — token huỷ. Trả về: Id khách sạn.
    /// Tác dụng phụ: không phân giải được ⇒ ghi <see cref="IHotelContext.Violation"/> rồi ném <see cref="HotelContextRequiredException"/> (⇒ 400 qua bộ lọc phạm vi).
    /// </summary>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Id khách sạn của vai trò.</returns>
    public static async Task<int> RequireHotelIdAsync(this IHotelContext hotelContext, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(hotelContext);
        var current = await hotelContext.GetHotelIdAsync(ct);
        if (current is not null)
            return current.Value;
        var missing = new HotelContextRequiredException();
        hotelContext.RecordViolation(missing);
        throw missing;
    }
}
