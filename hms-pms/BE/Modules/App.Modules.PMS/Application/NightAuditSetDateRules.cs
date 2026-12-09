namespace App.Modules.PMS.Application;

/// <summary>
/// Luật + câu của F-11-05 Sửa ngày hệ thống (đợt 3, A-135): ba điều kiện của ngày mới N (R-11-05-5, 6, 7 — kiểm ở xem trước và kiểm lại dưới khoá TX-18, R-11-05-9), <c>FromDate</c> của GATE-06 (R-11-05-10)
/// và các câu SRS. Mã có hậu tố [AI đề xuất] theo mục «Ngoại lệ & mã lỗi» của tệp chức năng.
/// </summary>
public static class NightAuditSetDateRules
{
    /// <summary>N bằng ngày hệ thống hiện tại (R-11-05-5).</summary>
    public const string CodeNewDateSame = "NEW_DATE_SAME";

    /// <summary>N lớn hơn ngày đồng hồ + 1 (R-11-05-6).</summary>
    public const string CodeNewDateTooLate = "NEW_DATE_TOO_LATE";

    /// <summary>N không lớn hơn ngày Close mới nhất (R-11-05-7).</summary>
    public const string CodeNewDateBeforeClose = "NEW_DATE_BEFORE_CLOSE";

    /// <summary>NewDate thiếu / không hợp lệ (R-11-05-22).</summary>
    public const string CodeNewDateInvalid = "NEW_DATE_INVALID";

    /// <summary>«Thiếu ngày mới hoặc ngày không hợp lệ» (R-11-05-22).</summary>
    public const string MsgNewDateInvalid = "Thiếu ngày mới hoặc ngày không hợp lệ";

    /// <summary>«Vui lòng nhập lý do sửa ngày hệ thống.» (R-11-05-18).</summary>
    public const string MsgReasonRequired = "Vui lòng nhập lý do sửa ngày hệ thống.";

    /// <summary>Lỗi ghi của TX-18 (R-11-05-26).</summary>
    public const string MsgSetDateFailed = "Sửa ngày hệ thống không thành công, chưa đổi gì. Thử lại hoặc báo quản lý.";

    /// <summary>Màn chưa chọn ngày mới [AI-PROPOSED].</summary>
    public const string MsgPickNewDate = "Chọn ngày mới để kiểm tra điều kiện sửa ngày hệ thống.";

    /// <summary>
    /// Hàm làm gì: kiểm ba điều kiện của N theo thứ tự R-11-05-5 → 6 → 7. Tham số: <paramref name="newDate"/> N; <paramref name="systemDate"/> D; <paramref name="clockDate"/> C (UTC+7);
    /// <paramref name="lastClosedDate"/> L (Date của dòng Close mới nhất, kể cả đã bị Mở lại; null = chưa có). Trả về: (mã, câu) của điều kiện vi phạm đầu tiên hoặc null. Tác dụng phụ: không.
    /// </summary>
    /// <param name="newDate">Ngày mới N.</param>
    /// <param name="systemDate">Ngày hệ thống D.</param>
    /// <param name="clockDate">Ngày đồng hồ C.</param>
    /// <param name="lastClosedDate">Ngày đóng gần nhất L hoặc null.</param>
    /// <returns>Vi phạm hoặc null.</returns>
    public static (string Code, string Message)? CheckNewDate(DateTime newDate, DateTime systemDate, DateTime clockDate, DateTime? lastClosedDate)
    {
        var n = newDate.Date;
        var d = systemDate.Date;
        var max = clockDate.Date.AddDays(1);
        if (n == d)
            return (CodeNewDateSame, $"Ngày mới phải khác ngày hệ thống hiện tại {NightAuditRules.Day(d)}.");
        if (n > max)
            return (CodeNewDateTooLate, $"Ngày mới {NightAuditRules.Day(n)} lớn hơn ngày hiện tại cộng một ngày {NightAuditRules.Day(max)}.");
        if (lastClosedDate is { } l && n <= l.Date)
            return (CodeNewDateBeforeClose, $"Ngày mới {NightAuditRules.Day(n)} phải lớn hơn ngày đã đóng gần nhất {NightAuditRules.Day(l.Date)}.");
        return null;
    }

    /// <summary>Hàm làm gì: <c>FromDate</c> của GATE-06 = ngày nhỏ hơn giữa N và D (R-11-05-10, A-135). Tham số: N, D. Trả về: ngày. Tác dụng phụ: không.</summary>
    /// <param name="newDate">Ngày mới N.</param>
    /// <param name="systemDate">Ngày hệ thống D.</param>
    /// <returns>FromDate.</returns>
    public static DateTime FromDate(DateTime newDate, DateTime systemDate) => newDate.Date < systemDate.Date ? newDate.Date : systemDate.Date;

    /// <summary>Hàm làm gì: câu khi GATE-06 còn vướng (R-11-05-11). Tham số: D, N, số vướng. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="systemDate">D.</param>
    /// <param name="newDate">N.</param>
    /// <param name="count">Số vướng.</param>
    /// <returns>Câu.</returns>
    public static string BlockedMessage(DateTime systemDate, DateTime newDate, int count)
        => $"Không thể sửa ngày hệ thống từ {NightAuditRules.Day(systemDate)} sang {NightAuditRules.Day(newDate)}: còn {count} vướng.";

    /// <summary>Hàm làm gì: câu sau commit (R-11-05 bước 6). Tham số: D, N. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="systemDate">D.</param>
    /// <param name="newDate">N.</param>
    /// <returns>Câu.</returns>
    public static string DoneMessage(DateTime systemDate, DateTime newDate)
        => $"Đã sửa ngày hệ thống từ {NightAuditRules.Day(systemDate)} sang {NightAuditRules.Day(newDate)}. Ngày hệ thống hiện tại là {NightAuditRules.Day(newDate)}.";

    /// <summary>Hàm làm gì: câu dải trạng thái khi đủ điều kiện [AI-PROPOSED]. Tham số: D, N. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="systemDate">D.</param>
    /// <param name="newDate">N.</param>
    /// <returns>Câu.</returns>
    public static string ReadyMessage(DateTime systemDate, DateTime newDate)
        => $"Có thể sửa ngày hệ thống từ {NightAuditRules.Day(systemDate)} sang {NightAuditRules.Day(newDate)}.";
}
