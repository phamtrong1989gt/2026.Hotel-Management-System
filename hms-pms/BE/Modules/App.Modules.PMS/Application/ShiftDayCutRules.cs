using System.Globalization;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật THUẦN của F-10-07 (MOD-10): dựng phong bì EV-10 / EV-11 cho <see cref="ShiftDayCutRecorder"/>, kiểm phong bì (R-10-07-6), mã và thông điệp vướng của các kiểm cổng MOD-10 (R-10-07-16, 26…34).
/// Không phụ thuộc CSDL — test được trực tiếp.
/// </summary>
public static class ShiftDayCutRules
{
    /// <summary>Mã module của các kiểm MOD-10 (R-10-07-14).</summary>
    public const string Module = "MOD-10";

    /// <summary>Mã lỗi phong bì thiếu trường bắt buộc (R-10-07-6) [AI đề xuất tên mã].</summary>
    public const string EnvelopeInvalidCode = "EVENT_ENVELOPE_INVALID";

    /// <summary>Mã lỗi khách sạn của sự kiện khác khách sạn của ngữ cảnh (R-10-07-39) [AI đề xuất tên mã].</summary>
    public const string HotelMismatchCode = "HOTEL_MISMATCH";

    /// <summary>NA-11 — giao dịch tiền mặt ngày D không gắn ca (Chặn).</summary>
    public const string CashNoShift = "TIEN_MAT_KHONG_CA";

    /// <summary>NA-12 (a) — giao dịch gắn ca sai (Cảnh báo cần lý do).</summary>
    public const string WrongShift = "GIAO_DICH_GAN_CA_SAI";

    /// <summary>NA-12 (b) — giao dịch khác chủ ca (Cảnh báo).</summary>
    public const string OtherOwner = "GIAO_DICH_KHAC_CHU_CA";

    /// <summary>NA-13 (a) — ca đóng lệch số liệu (Cảnh báo cần lý do).</summary>
    public const string ClosedMismatch = "CA_DONG_LECH_SO_LIEU";

    /// <summary>NA-13 (b) — ca thiếu giải trình (Cảnh báo).</summary>
    public const string MissingExplanation = "CA_THIEU_GIAI_TRINH";

    /// <summary>NA-13 (c) — ghi sau lần đếm đầu (Cảnh báo).</summary>
    public const string AfterFirstCount = "CA_GHI_SAU_DEM_DAU";

    /// <summary>NA-14 — ca còn mở của chính người đóng ngày (Chặn từ decisions #47; trước đó Cảnh báo khi quá <c>MaxShiftHours</c> giờ; từ #48 đổi tên mã từ <c>CA_NGUOI_DONG_QUA_24H</c> cho khớp nghĩa).</summary>
    public const string OwnOpen = "CA_CUA_MINH_CON_MO";

    /// <summary>GATE-06 — ca mở sau thời điểm đóng ngày (Chặn).</summary>
    public const string AfterDayCut = "CA_SAU_DONG_NGAY";

    /// <summary>GATE-06 — chưa nhận sự kiện đóng ngày / mốc mới nhất là Reopen.</summary>
    public const string EventNotReceived = "CA_CHUA_NHAN_SU_KIEN";

    /// <summary>GATE-06 (Sửa ngày hệ thống) — ca có từ <c>FromDate</c> (Chặn).</summary>
    public const string FromEditedDate = "CA_TU_NGAY_SUA";

    /// <summary>Thông điệp: chưa có dòng mốc nào (R-10-07-33; A-126 hạ mức Cảnh báo — OQ-M10-043).</summary>
    public const string NoCutMessage = "Chưa xử lý xong sự kiện đóng ngày của ca, thử lại sau ít phút.";

    /// <summary>Thông điệp: dòng mốc mới nhất là Reopen (R-10-07-33).</summary>
    public const string LatestReopenMessage = "Ngày gần nhất đã được mở lại, không có ngày đã đóng để mở lại.";

    /// <summary>
    /// Hàm làm gì: mã sự kiện TẤT ĐỊNH của phong bì khi bộ phát H3 chưa mang <c>EventId</c> (A-55; decisions #23): <c>EV-10:{HotelId}:{NightAuditLogId}</c> / <c>EV-11:…</c>.
    /// Tham số: loại; khách sạn; mã dòng nhật ký. Trả về: chuỗi ≤ 64 ký tự (cột <c>varchar(64)</c>). Tác dụng phụ: không.
    /// </summary>
    /// <param name="action">Close ⇒ EV-10 · Reopen ⇒ EV-11.</param>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="nightAuditLogId">Mã dòng nhật ký.</param>
    /// <returns>Mã sự kiện.</returns>
    public static string EventId(ENightAuditAction action, int hotelId, int nightAuditLogId)
        => string.Create(CultureInfo.InvariantCulture, $"{(action == ENightAuditAction.Reopen ? "EV-11" : "EV-10")}:{hotelId}:{nightAuditLogId}");

    /// <summary>Hàm làm gì: phong bì của EV-10. Tham số: sự kiện. Trả về: phong bì (trường không hợp lệ ⇒ trống — decisions #24). Tác dụng phụ: không.</summary>
    /// <param name="event">EV-10.</param>
    /// <returns>Phong bì.</returns>
    public static ShiftDayCutEnvelope FromClosed(NightAuditClosedEvent @event)
    {
        ArgumentNullException.ThrowIfNull(@event);
        return Build(ENightAuditAction.Close, @event.HotelId, @event.NightAuditLogId, @event.ClosedDate, @event.OccurredAt, @event.UserId);
    }

    /// <summary>Hàm làm gì: phong bì của EV-11. Tham số: sự kiện. Trả về: phong bì. Tác dụng phụ: không.</summary>
    /// <param name="event">EV-11.</param>
    /// <returns>Phong bì.</returns>
    public static ShiftDayCutEnvelope FromReopened(NightAuditReopenedEvent @event)
    {
        ArgumentNullException.ThrowIfNull(@event);
        return Build(ENightAuditAction.Reopen, @event.HotelId, @event.NightAuditLogId, @event.ReopenedDate, @event.OccurredAt, @event.UserId);
    }

    /// <summary>
    /// Hàm làm gì: lý do phong bì KHÔNG ghi được (R-10-07-6): thiếu mã dòng nhật ký hoặc thời điểm; khách sạn không hợp lệ. Tham số: phong bì.
    /// Trả về: tên trường thiếu, hoặc <c>null</c> khi ghi được (thiếu người / ngày vẫn ghi). Tác dụng phụ: không.
    /// </summary>
    /// <param name="envelope">Phong bì.</param>
    /// <returns>Tên trường thiếu hoặc null.</returns>
    public static string? EnvelopeError(ShiftDayCutEnvelope envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        if (envelope.HotelId <= 0)
            return nameof(ShiftDayCutEnvelope.HotelId);
        if (envelope.NightAuditLogId is not > 0)
            return nameof(ShiftDayCutEnvelope.NightAuditLogId);
        return envelope.CutAt is null ? nameof(ShiftDayCutEnvelope.CutAt) : null;
    }

    /// <summary>Hàm làm gì: dựng dòng mốc từ phong bì hợp lệ. Tham số: phong bì; giờ nhận (UTC+7). Trả về: dòng chưa lưu (<c>HotelId</c> do repository có phạm vi đóng dấu lại). Tác dụng phụ: không.</summary>
    /// <param name="envelope">Phong bì đã qua <see cref="EnvelopeError"/>.</param>
    /// <param name="receivedAt">Giờ MOD-10 nhận.</param>
    /// <returns>Dòng mốc.</returns>
    public static ShiftDayCut ToRow(ShiftDayCutEnvelope envelope, DateTime receivedAt)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        return new ShiftDayCut
        {
            HotelId = envelope.HotelId, NightAuditLogId = envelope.NightAuditLogId!.Value, Action = envelope.Action, BusinessDate = envelope.BusinessDate?.Date,
            CutAt = envelope.CutAt!.Value, CutByUserId = envelope.CutByUserId, EventId = envelope.EventId, CreatedDate = receivedAt,
        };
    }

    /// <summary>Hàm làm gì: ngày dạng dd/MM/yyyy hoặc «không rõ» khi trống (R-10-05-21 [AI đề xuất]). Tham số: ngày. Trả về: chuỗi. Tác dụng phụ: không.</summary>
    /// <param name="date">Ngày (có thể trống).</param>
    /// <returns>Chuỗi hiển thị.</returns>
    public static string DayOrUnknown(DateTime? date) => date is { } d ? NightAuditRules.Day(d) : "không rõ";

    /// <summary>Hàm làm gì: thông điệp <c>CA_SAU_DONG_NGAY</c> (R-10-07-33). Tham số: tên chủ ca; giờ mở; ngày đã đóng. Trả về: chuỗi. Tác dụng phụ: không.</summary>
    /// <param name="userName">Tên chủ ca.</param>
    /// <param name="openedAt">Giờ mở ca.</param>
    /// <param name="closedDay">Ngày kinh doanh của mốc Close mới nhất.</param>
    /// <returns>Thông điệp.</returns>
    public static string AfterDayCutMessage(string userName, DateTime openedAt, DateTime? closedDay)
        => $"Ca của {userName} mở lúc {ShiftRules.FormatTime(openedAt)} đã mở sau khi đóng ngày {DayOrUnknown(closedDay)}.";

    /// <summary>Hàm làm gì: thông điệp <c>CA_TU_NGAY_SUA</c> (R-10-07-34). Tham số: tên chủ ca; giờ mở; <c>FromDate</c>. Trả về: chuỗi. Tác dụng phụ: không.</summary>
    /// <param name="userName">Tên chủ ca.</param>
    /// <param name="openedAt">Giờ mở ca.</param>
    /// <param name="fromDate">Ngày bắt đầu bị sửa.</param>
    /// <returns>Thông điệp.</returns>
    public static string FromEditedDateMessage(string userName, DateTime openedAt, DateTime fromDate)
        => $"Ca của {userName} mở lúc {ShiftRules.FormatTime(openedAt)} đã có từ ngày {NightAuditRules.Day(fromDate)}, chưa sửa được ngày hệ thống.";

    private static ShiftDayCutEnvelope Build(ENightAuditAction action, int hotelId, int logId, DateTime businessDate, DateTime occurredAt, int userId)
        => new(EventId(action, hotelId, logId), hotelId, logId > 0 ? logId : null, action,
            businessDate == default ? null : businessDate.Date, occurredAt == default ? null : occurredAt, userId > 0 ? userId : null);
}
