using System.Globalization;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật NGÀY của ngày hệ thống (MOD-11 · F-11-01 R-11-01-5…9, 14, 15) — hàm thuần: ngày đồng hồ và ngày bắt đầu đều theo giờ Việt Nam UTC+7. Mã + câu từ chối theo mục «Ngoại lệ &amp; mã lỗi» của F-11-01 (mã dùng chung với F-02-01 R-02-01-28).
/// </summary>
public static class NightAuditDateRules
{
    /// <summary>Mã từ chối: ngày bắt đầu thiếu / không hợp lệ (R-11-01-5).</summary>
    public const string StartDateRequiredCode = "START_DATE_REQUIRED";

    /// <summary>Mã từ chối: ngày bắt đầu lớn hơn ngày đồng hồ cộng một ngày (R-11-01-6).</summary>
    public const string StartDateTooLateCode = "START_DATE_TOO_LATE";

    /// <summary>Mã từ chối: ngày bắt đầu trước 2000-01-01 (R-11-01-7).</summary>
    public const string StartDateTooEarlyCode = "START_DATE_TOO_EARLY";

    /// <summary>Mã từ chối: khách sạn đã có ngày hệ thống (R-11-01-10).</summary>
    public const string TimeSystemExistsCode = "TIMESYSTEM_EXISTS";

    /// <summary>Câu từ chối khi thiếu ngày bắt đầu (R-11-01-5).</summary>
    public const string StartDateRequiredMessage = "Không tạo được khách sạn: thiếu ngày hệ thống bắt đầu hoặc ngày không hợp lệ";

    /// <summary>Câu từ chối khi khách sạn đã có dòng ngày hệ thống (R-11-01-10).</summary>
    public const string TimeSystemExistsMessage = "Không tạo được khách sạn: khách sạn đã có ngày hệ thống";

    /// <summary>Cận dưới cứng của ngày bắt đầu — đúng ngày này được chấp nhận (R-11-01-7).</summary>
    public static readonly DateTime MinStartDate = new(2000, 1, 1);

    /// <summary>
    /// Hàm làm gì: ngày đồng hồ theo UTC+7 từ đồng hồ ứng dụng (<c>AppClock.UtcNow</c> — test đặt được) (R-11-01-14). Trả về: phần ngày, giờ 00:00:00, Kind không xác định. Tác dụng phụ: không.
    /// </summary>
    /// <returns>Hôm nay theo giờ Việt Nam.</returns>
    public static DateTime ClockDate() => DateTime.SpecifyKind(AppClock.UtcNow.AddHours(7).Date, DateTimeKind.Unspecified);

    /// <summary>
    /// Hàm làm gì: chuẩn hoá ngày bắt đầu (R-11-01-9): <c>Utc</c> ⇒ cộng 7 giờ; <c>Local</c> ⇒ đổi sang UTC rồi cộng 7 giờ; không mang múi giờ ⇒ coi là giờ UTC+7; lấy phần ngày.
    /// Tham số: <paramref name="value"/> — giá trị nhận được. Trả về: ngày thuần (giờ 00:00:00, Kind không xác định). Tác dụng phụ: không.
    /// </summary>
    /// <param name="value">Ngày bắt đầu nhận được.</param>
    /// <returns>Ngày thuần theo UTC+7.</returns>
    public static DateTime ToBusinessDate(DateTime value)
    {
        var vietnam = value.Kind switch
        {
            DateTimeKind.Utc => value.AddHours(7),
            DateTimeKind.Local => value.ToUniversalTime().AddHours(7),
            _ => value,
        };
        return DateTime.SpecifyKind(vietnam.Date, DateTimeKind.Unspecified);
    }

    /// <summary>
    /// Hàm làm gì: kiểm hai cận của ngày bắt đầu ĐÃ chuẩn hoá (R-11-01-6, 7): lớn hơn ngày đồng hồ + 1 ⇒ từ chối; trước 2000-01-01 ⇒ từ chối; lùi về quá khứ KHÔNG bị từ chối (R-11-01-8).
    /// Tham số: <paramref name="businessDate"/> — ngày đã cắt giờ; <paramref name="clockDate"/> — ngày đồng hồ UTC+7. Trả về: (mã, câu) khi sai, <c>null</c> khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="businessDate">Ngày bắt đầu đã chuẩn hoá.</param>
    /// <param name="clockDate">Ngày đồng hồ UTC+7.</param>
    /// <returns>Lý do từ chối hoặc <c>null</c>.</returns>
    public static (string Code, string Message)? CheckStartDate(DateTime businessDate, DateTime clockDate)
    {
        var limit = clockDate.Date.AddDays(1);
        if (businessDate.Date > limit)
            return (StartDateTooLateCode, $"Không tạo được khách sạn: ngày hệ thống bắt đầu {Show(businessDate)} lớn hơn ngày hiện tại cộng một ngày {Show(limit)}.");
        if (businessDate.Date < MinStartDate)
            return (StartDateTooEarlyCode, $"Không tạo được khách sạn: ngày hệ thống bắt đầu {Show(businessDate)} trước 2000-01-01.");
        return null;
    }

    /// <summary>
    /// Hàm làm gì: số ngày chênh <c>LagDays</c> = ngày đồng hồ trừ ngày hệ thống (R-11-01-15): dương = ngày hệ thống trễ, âm = vượt ngày đồng hồ. Trả về: số ngày. Tác dụng phụ: không.
    /// </summary>
    /// <param name="clockDate">Ngày đồng hồ UTC+7.</param>
    /// <param name="businessDate">Ngày hệ thống.</param>
    /// <returns>Số ngày chênh lệch.</returns>
    public static int LagDays(DateTime clockDate, DateTime businessDate) => (clockDate.Date - businessDate.Date).Days;

    /// <summary>Hàm làm gì: hiện ngày dạng <c>dd/MM/yyyy</c> (bất biến văn hoá) trong câu từ chối. Tham số: <paramref name="date"/> — ngày. Trả về: chuỗi.</summary>
    /// <param name="date">Ngày cần hiện.</param>
    /// <returns>Chuỗi <c>dd/MM/yyyy</c>.</returns>
    private static string Show(DateTime date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
}
