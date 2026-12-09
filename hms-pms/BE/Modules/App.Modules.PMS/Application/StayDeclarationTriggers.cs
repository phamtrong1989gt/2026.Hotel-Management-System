namespace App.Modules.PMS.Application;

/// <summary>
/// Mã nguyên nhân đổi trạng thái ghi ở <c>StayDeclarationHistory.Trigger</c> (EStayDeclarationTrigger của enums.md; CHECK của DDL) — module #37.
/// Mã sự kiện (EV-xx) chỉ dùng khi bên nhận sự kiện được nối (decisions #9); lượt này ghi REFRESH / EXPORT / CONFIRM / REPORT_ERROR / RETRY / REDECLARE / OBSOLETE.
/// </summary>
public static class StayDeclarationTriggers
{
    /// <summary>Làm mới dữ liệu (nút Làm mới hoặc làm mới tự động trước lệnh ghi) — R-07-01-38.</summary>
    public const string Refresh = "REFRESH";

    /// <summary>Xuất file (K45).</summary>
    public const string Export = "EXPORT";

    /// <summary>Xác nhận đã khai báo (K46).</summary>
    public const string Confirm = "CONFIRM";

    /// <summary>Báo lỗi (K47).</summary>
    public const string ReportError = "REPORT_ERROR";

    /// <summary>Thử lại (K48).</summary>
    public const string Retry = "RETRY";

    /// <summary>Khai báo lại (K49).</summary>
    public const string Redeclare = "REDECLARE";

    /// <summary>Đổi cờ hết hiệu lực do bước làm mới (R-07-01-51).</summary>
    public const string Obsolete = "OBSOLETE";

    /// <summary>
    /// Hàm làm gì: nhãn tiếng Việt của mã nguyên nhân để hiện ở lịch sử. Tham số: <paramref name="trigger"/> — mã. Trả về: nhãn (mã lạ ⇒ chính mã). Tác dụng phụ: không.
    /// </summary>
    /// <param name="trigger">Mã nguyên nhân.</param>
    /// <returns>Nhãn hiển thị.</returns>
    public static string DisplayName(string? trigger) => trigger switch
    {
        Refresh => "Làm mới dữ liệu",
        Export => "Xuất file",
        Confirm => "Xác nhận đã khai báo",
        ReportError => "Báo lỗi",
        Retry => "Thử lại",
        Redeclare => "Khai báo lại",
        Obsolete => "Đổi hiệu lực hồ sơ",
        "RETENTION" => "Hết thời hạn lưu",
        null or "" => string.Empty,
        _ when trigger.StartsWith("EV-", StringComparison.Ordinal) => "Sự kiện " + trigger,
        _ => trigger,
    };
}
