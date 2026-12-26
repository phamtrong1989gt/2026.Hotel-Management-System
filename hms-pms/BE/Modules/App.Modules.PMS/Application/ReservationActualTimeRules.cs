using System.Diagnostics.CodeAnalysis;
using App.Modules.PMS.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Giờ nhận / trả THỰC TẾ do người dùng xác nhận lúc Check-in / Check-out (dev chốt 2026-12-04, decisions #101 — ĐỔI R-06-05-19 «chỉ giờ máy chủ» và R-06-07-7 «cần mã + lý do»)
/// và GIỜ NGHIỆP VỤ của module (ĐỔI 2026-12-04 theo dev, decisions #102, lessons #34): «NHẬT KÝ theo giờ thật (now), XỬ LÝ GIAO DỊCH theo NGÀY HỆ THỐNG».
/// (1) Mốc mặc định của ô giờ = NGÀY HỆ THỐNG + giờ hiện tại (<see cref="DefaultStamp"/>) — ngày hệ thống trễ ngày đồng hồ (chưa Đóng ngày) vẫn ghi đúng ngày nghiệp vụ. Giờ THỰC TẾ dùng <see cref="ActualStamp"/>; riêng Check-in thuê NGÀY khi đồng hồ đã qua ngày hệ thống dùng <see cref="CheckInDefault"/> (A-233 bản thu hẹp); hộp nhận mốc qua <see cref="Marks"/>.
/// (2) «Hiện tại» để so (giới hạn trên của giờ thực tế, hạn tạm giữ) = <see cref="BusinessNow"/>: ngày đồng hồ đã QUA ngày hệ thống ⇒ cuối ngày hệ thống (cả ngày đó đã là quá khứ —
///     Check-in muộn qua nửa đêm nhập được 23:50, decisions #102 mục 7 [AI-PROPOSED]); còn lại = ngày hệ thống + giờ hiện tại.
/// (3) Check-in không trước 00:00 ngày hệ thống (R-06-05-4 (3)); Check-out không trước 00:00 ngày hệ thống và không trước giờ nhận thực tế (R-06-07-7).
/// Tính theo PHÚT (giây bỏ). Không đọc / ghi dữ liệu — test được độc lập. KHÔNG đổi luật tiền: phụ thu EAL_IN / EAL_OUT vẫn do Folio (GATE-02 / GATE-03 nhận giờ thực tế).
/// </summary>
public static class ReservationActualTimeRules
{
    /// <summary>Giờ nhận thực tế sau thời điểm hiện tại.</summary>
    public const string MsgCheckInAfterNow = "Giờ nhận thực tế không được sau giờ hiện tại";

    /// <summary>Giờ nhận thực tế trước ngày hệ thống.</summary>
    public const string MsgCheckInBeforeDay = "Giờ nhận thực tế không được trước ngày hệ thống";

    /// <summary>Giờ trả thực tế trước ngày hệ thống (ĐỔI 2026-12-04 theo dev — ngày của ô = ngày hệ thống).</summary>
    public const string MsgCheckOutBeforeDay = "Giờ rời thực không được trước ngày hệ thống";

    /// <summary>Đồng hồ chưa tới ngày hệ thống: cận dưới là ngày hiện tại của đồng hồ (R-06-05-19).</summary>
    public const string MsgCheckInBeforeToday = "Giờ nhận thực tế không được trước ngày hiện tại";

    public const string MsgCheckOutBeforeToday = "Giờ rời thực không được trước ngày hiện tại";

    /// <summary>
    /// Giờ trả thực tế bị KHOÁ khi đã có tiền giờ hoặc phụ phí VỀ MUỘN — hai khoản tính theo giờ trả (R-06-07-6, dev 2026-12-13). Phụ phí ĐẾN SỚM tính theo giờ nhận nên không khoá.
    /// </summary>
    public static bool LocksCheckOut([NotNullWhen(true)] FolioRoomFacts? facts) => facts is { HasRoomHour: true } or { HasEalOut: true };

    /// <summary>Bỏ giây / phần nhỏ hơn phút (ô giờ của giao diện chỉ tới phút).</summary>
    public static DateTime Minute(DateTime value) => new(value.Year, value.Month, value.Day, value.Hour, value.Minute, 0, value.Kind);

    /// <summary>Mốc MẶC ĐỊNH của giờ nghiệp vụ = phần ngày của <paramref name="systemDate"/> + giờ trong ngày của <paramref name="now"/> (giữ giây; dev 2026-12-04, decisions #102 mục 4).</summary>
    public static DateTime DefaultStamp(DateTime now, DateTime systemDate) => systemDate.Date + now.TimeOfDay;

    /// <summary>
    /// «Bây giờ» theo NGÀY HỆ THỐNG để SO (giờ thực tế không được sau, hạn tạm giữ đã qua): ngày đồng hồ &gt; ngày hệ thống ⇒ cuối ngày hệ thống (23:59:59.9999999);
    /// còn lại ⇒ <see cref="DefaultStamp"/> (= <paramref name="now"/> khi hai ngày bằng nhau).
    /// </summary>
    public static DateTime BusinessNow(DateTime now, DateTime systemDate)
        => now.Date > systemDate.Date ? systemDate.Date.AddDays(1).AddTicks(-1) : DefaultStamp(now, systemDate);

    /// <summary>
    /// Đồng hồ CHƯA tới ngày hệ thống (đóng ngày trước nửa đêm) — dev chốt 2026-12-11: giờ nhận / trả THỰC TẾ khi đó là giờ đồng hồ thật, không ghép ngày hệ thống
    /// (ghép thì giờ nằm ở tương lai: không tính được tiền giờ, không trả được phòng). Ngày hạch toán vẫn là ngày hệ thống; tạm giữ / tồn phòng vẫn dùng <see cref="BusinessNow"/>.
    /// </summary>
    public static bool ClockBehind(DateTime now, DateTime systemDate) => now.Date < systemDate.Date;

    /// <summary>Cận cuối của giờ nghiệp vụ: 23:59 của <paramref name="systemDate"/>.</summary>
    public static DateTime DayEnd(DateTime systemDate) => systemDate.Date.AddHours(23).AddMinutes(59);

    /// <summary>Đồng hồ đã QUA ngày hệ thống (chưa Đóng ngày, đã qua nửa đêm).</summary>
    public static bool ClockPast(DateTime now, DateTime systemDate) => now.Date > systemDate.Date;

    /// <summary>Mốc mặc định của ô giờ THỰC TẾ: đồng hồ chưa tới ngày hệ thống ⇒ giờ thật (ghép ngày hệ thống sẽ ra giờ tương lai — dev 2026-12-11); còn lại ⇒ <see cref="DefaultStamp"/>.</summary>
    public static DateTime ActualStamp(DateTime now, DateTime systemDate) => ClockBehind(now, systemDate) ? now : DefaultStamp(now, systemDate);   // [giờ-thật] đồng hồ chưa tới ngày hệ thống

    /// <summary>
    /// Mốc mặc định của giờ NHẬN thực tế (A-233 bản thu hẹp, R-06-05-19 (b)): thuê NGÀY và đồng hồ đã qua ngày hệ thống ⇒ 23:59 của ngày hệ thống (ghép giờ rạng sáng cho ra giờ sớm hơn cả giờ khách đến,
    /// gợi ý sai phụ phí đến sớm — A1-1); thuê GIỜ và mọi ca khác ⇒ <see cref="ActualStamp"/> (giữ thời lượng thuê giờ). Check-out, hộp khách KHÔNG dùng hàm này.
    /// </summary>
    public static DateTime CheckInDefault(DateTime now, DateTime systemDate, bool hourly)
        => !hourly && ClockPast(now, systemDate) ? DayEnd(systemDate) : ActualStamp(now, systemDate);

    /// <summary>«Bây giờ» để chặn trên giờ THỰC TẾ.</summary>
    public static DateTime ActualNow(DateTime now, DateTime systemDate) => ClockBehind(now, systemDate) ? now : BusinessNow(now, systemDate);   // [giờ-thật] cùng lý do với ActualStamp

    /// <summary>Ngày sớm nhất của giờ THỰC TẾ (chặn dưới).</summary>
    public static DateTime ActualMinDate(DateTime now, DateTime systemDate) => ClockBehind(now, systemDate) ? now.Date : systemDate.Date;

    /// <summary>
    /// Lỗi của giờ nhận thực tế người dùng gửi (câu nguyên văn) hoặc null: sau <see cref="BusinessNow"/> (so theo phút — giờ mặc định lấy từ máy chủ nên không bị từ chối oan)
    /// hoặc trước 00:00 của <paramref name="systemDate"/>.
    /// </summary>
    public static string? CheckInIssue(DateTime actual, DateTime now, DateTime systemDate)
    {
        if (Minute(actual) > Minute(ActualNow(now, systemDate)))
            return MsgCheckInAfterNow;
        if (actual >= ActualMinDate(now, systemDate))
            return null;
        return ClockBehind(now, systemDate) ? MsgCheckInBeforeToday : MsgCheckInBeforeDay;
    }

    /// <summary>Lỗi của giờ trả thực tế (câu nguyên văn) hoặc null: sau <see cref="BusinessNow"/> (theo phút), trước 00:00 ngày hệ thống, hoặc trước <paramref name="checkedIn"/> (R-06-07-7).</summary>
    public static string? CheckOutIssue(DateTime actual, DateTime now, DateTime systemDate, DateTime? checkedIn)
    {
        if (Minute(actual) > Minute(ActualNow(now, systemDate)))
            return ReservationEditRules.MsgActualAfterNow;
        if (actual < ActualMinDate(now, systemDate))
            return ClockBehind(now, systemDate) ? MsgCheckOutBeforeToday : MsgCheckOutBeforeDay;
        return checkedIn is { } inAt && Minute(actual) < Minute(inAt) ? ReservationEditRules.MsgActualBeforeIn : null;
    }

    /// <summary>
    /// MỐC GIỜ trả cho hộp (A-233): MỘT chỗ duy nhất quyết ba nhánh «đồng hồ chưa tới / bằng / đã qua ngày hệ thống» — giao diện chỉ đọc kết quả.
    /// <paramref name="now"/> là giờ máy chủ (<c>AppClock.Now</c>), <paramref name="systemDate"/> là ngày hệ thống lệnh đã đọc; <paramref name="hourly"/> = phòng-đơn thuê giờ (chỉ đổi <c>CheckInDefault</c>). Mọi mốc đến phút, Kind không xác định.
    /// </summary>
    public static TimeMarksDTO Marks(DateTime now, DateTime systemDate, bool hourly = false)
    {
        static DateTime At(DateTime value) => DateTime.SpecifyKind(Minute(value), DateTimeKind.Unspecified);
        return new TimeMarksDTO
        {
            SystemDate = At(systemDate.Date),
            ServerNow = At(now),
            ActualDefault = At(ActualStamp(now, systemDate)),
            CheckInDefault = At(CheckInDefault(now, systemDate, hourly)),
            ActualMin = At(ActualMinDate(now, systemDate)),
            ActualMax = At(ActualNow(now, systemDate)),
            BusinessNow = At(BusinessNow(now, systemDate)),
            Limit = At(DayEnd(systemDate)),
            ClockBehind = ClockBehind(now, systemDate),
            ClockPast = ClockPast(now, systemDate),
        };
    }

    /// <summary>
    /// Chữ nhật ký cho giờ thực tế: «dd/MM/yyyy HH:mm»; khác mốc mặc định <paramref name="defaultStamp"/> (theo phút) thì kèm «(người dùng chỉnh, …)». Mốc mặc định trùng giờ máy chủ <paramref name="now"/> ⇒ «giờ máy chủ HH:mm»;
    /// không trùng (ngày hệ thống trễ ngày đồng hồ, mốc 23:59, không trước giờ nhận, giờ đã tính tiền) ⇒ ghi cả hai: «mặc định HH:mm, giờ máy chủ dd/MM HH:mm».
    /// </summary>
    public static string LogText(DateTime actual, DateTime defaultStamp, DateTime now)
    {
        var invariant = System.Globalization.CultureInfo.InvariantCulture;
        var text = actual.ToString("dd/MM/yyyy HH:mm", invariant);
        if (Minute(actual) == Minute(defaultStamp))
            return text;
        var mark = Minute(defaultStamp) == Minute(now)
            ? $"giờ máy chủ {now.ToString("HH:mm", invariant)}"
            : $"mặc định {defaultStamp.ToString("HH:mm", invariant)}, giờ máy chủ {now.ToString("dd/MM HH:mm", invariant)}";
        return $"{text} (người dùng chỉnh, {mark})";
    }
}
