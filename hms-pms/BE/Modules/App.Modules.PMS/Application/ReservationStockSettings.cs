using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Tham số của Tồn theo khoảng thời gian (ĐỔI 2026-12-04 theo dev, Reservation decisions #104): giờ nhận / trả CHUẨN CF-07 (ranh giới «đêm» của cửa sổ từng đêm và của khoá phòng)
/// và đệm dọn phòng CF-17 (<c>Hotel.CleaningBufferMinutes</c>) cộng vào giờ trả của mọi phòng-đơn thuê ngày.
/// </summary>
/// <param name="StdIn">Giờ nhận chuẩn.</param>
/// <param name="StdOut">Giờ trả chuẩn.</param>
/// <param name="BufferMinutes">Đệm dọn (phút, âm ⇒ 0).</param>
public sealed record ReservationStockSettings(TimeOnly StdIn, TimeOnly StdOut, int BufferMinutes)
{
    /// <summary>Đệm dọn dạng khoảng thời gian (không âm).</summary>
    public TimeSpan Buffer => TimeSpan.FromMinutes(Math.Max(BufferMinutes, 0));

    /// <summary>Hàm làm gì: dựng từ cấu hình khách sạn (thiếu ⇒ 14:00 / 12:00, đệm 0). Tham số: khách sạn. Trả về: tham số Tồn. Tác dụng phụ: không.</summary>
    /// <param name="hotel">Khách sạn đang mở (null ⇒ mặc định).</param>
    /// <returns>Tham số Tồn.</returns>
    public static ReservationStockSettings Of(Hotel? hotel)
    {
        var (stdIn, stdOut) = ReservationRules.StandardTimes(hotel?.SettingCheckInTime, hotel?.SettingCheckOutTime);
        return new ReservationStockSettings(stdIn, stdOut, hotel?.CleaningBufferMinutes ?? 0);
    }
}
