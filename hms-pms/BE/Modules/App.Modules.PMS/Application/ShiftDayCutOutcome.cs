namespace App.Modules.PMS.Application;

/// <summary>Kết quả xử lý MỘT sự kiện EV-10 / EV-11 của <see cref="ShiftDayCutRecorder"/> (F-10-07). Mọi giá trị trừ <see cref="Failed"/> nghĩa là «đã xử lý xong» (R-10-07-3, 6).</summary>
public enum ShiftDayCutOutcome : byte
{
    /// <summary>Đã ghi đúng một dòng <c>ShiftDayCut</c>.</summary>
    Written = 0,

    /// <summary>Đã có dòng cùng <c>EventId</c> hoặc cùng (<c>HotelId</c>, <c>NightAuditLogId</c>) — bỏ qua (R-10-07-3).</summary>
    Duplicate = 1,

    /// <summary>Phong bì thiếu <c>NightAuditLogId</c> / <c>CutAt</c> — không ghi, đã log lỗi (R-10-07-6, <c>EVENT_ENVELOPE_INVALID</c>).</summary>
    Invalid = 2,

    /// <summary>Khách sạn của sự kiện khác khách sạn của ngữ cảnh — không ghi, đã log lỗi (R-10-07-39, <c>HOTEL_MISMATCH</c>).</summary>
    HotelMismatch = 3,

    /// <summary>Lỗi kỹ thuật — không ghi, đã log lỗi; KHÔNG ném (A-123, A-126 mục 3).</summary>
    Failed = 4,
}
