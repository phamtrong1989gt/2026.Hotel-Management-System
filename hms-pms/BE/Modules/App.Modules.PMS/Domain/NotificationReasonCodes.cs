namespace App.Modules.PMS.Domain;

/// <summary>
/// Mã lý do của dòng nhật ký Failed / Skipped / Bounced (MOD-14, BR-M14-055, R-14-04-22; <c>enums.md</c> ENotificationReasonCode — CSDL lưu CHUỖI mã, cột <c>nvarchar(50)</c>).
/// Mười lăm mã của SRS + hai mã của DEV CHỐT 2 (A-147: <see cref="UnknownResult"/>, <see cref="RouteNotConfigured"/>) — hai mã mới cần script nới <c>CK_NotificationLog_ReasonCode</c>
/// (<c>scripts/sql/2026-12-03_notification-log-reason-codes.sql</c>). Giá trị mới chỉ thêm ở cuối (CR-02).
/// </summary>
public static class NotificationReasonCodes
{
    /// <summary>Skipped — không có quy tắc hoạt động.</summary>
    public const string NoRule = "KHONG_CO_QUY_TAC";

    /// <summary>Skipped — không có nhà cung cấp (dòng cũ; theo A-101 thay bằng <see cref="RouteNotConfigured"/>).</summary>
    public const string NoProvider = "KHONG_CO_NHA_CUNG_CAP";

    /// <summary>Skipped — không có bộ chuyển đổi (chỉ còn ở dòng cũ, A-101).</summary>
    public const string NoAdapter = "KHONG_CO_BO_CHUYEN_DOI";

    /// <summary>Skipped — mẫu không hoạt động hoặc không còn.</summary>
    public const string TemplateInactive = "MAU_KHONG_HOAT_DONG";

    /// <summary>Skipped — không xác định được người nhận.</summary>
    public const string NoRecipient = "KHONG_CO_NGUOI_NHAN";

    /// <summary>Skipped — địa chỉ trống hoặc sai dạng.</summary>
    public const string NoAddress = "KHONG_CO_DIA_CHI";

    /// <summary>Skipped — khách không đồng ý (nhóm nhắc và tiếp thị).</summary>
    public const string NoConsent = "KHONG_DONG_Y";

    /// <summary>Skipped — khách đã ẩn danh hoá.</summary>
    public const string Anonymized = "DA_AN_DANH";

    /// <summary>Skipped — đối tượng đã đổi trạng thái.</summary>
    public const string StateChanged = "DA_DOI_TRANG_THAI";

    /// <summary>Failed — nhà cung cấp lỗi.</summary>
    public const string ProviderError = "NHA_CUNG_CAP_LOI";

    /// <summary>Failed — không đọc được dữ liệu để dựng nội dung.</summary>
    public const string DataUnreadable = "KHONG_DOC_DUOC_DU_LIEU";

    /// <summary>Bounced — thư trả lại.</summary>
    public const string Bounced = "THU_TRA_LAI";

    /// <summary>Skipped — đã quá hạn gửi.</summary>
    public const string Expired = "QUA_HAN";

    /// <summary>Skipped — đơn kênh bán.</summary>
    public const string ChannelOrder = "DON_KENH_BAN";

    /// <summary>Skipped — đơn tạm giữ.</summary>
    public const string HeldOrder = "DON_TAM_GIU";

    /// <summary>Failed — lõi trả <c>SubmissionUnknown</c>: KHÔNG tự thử lại, gửi lại tay được (DEV CHỐT 2, A-147).</summary>
    public const string UnknownResult = "KHONG_RO_KET_QUA";

    /// <summary>Skipped — lõi chưa có tuyến gửi (<c>route_not_configured</c>, DEV CHỐT 2, A-147).</summary>
    public const string RouteNotConfigured = "CHUA_CAU_HINH_TUYEN";

    /// <summary>Tên hiển thị của từng mã (thứ tự = thứ tự danh mục).</summary>
    public static IReadOnlyList<KeyValuePair<string, string>> All { get; } =
    [
        new(NoRule, "Không có quy tắc"),
        new(NoProvider, "Không có nhà cung cấp"),
        new(NoAdapter, "Không có bộ chuyển đổi"),
        new(TemplateInactive, "Mẫu không hoạt động"),
        new(NoRecipient, "Không có người nhận"),
        new(NoAddress, "Không có địa chỉ"),
        new(NoConsent, "Khách không đồng ý"),
        new(Anonymized, "Khách đã ẩn danh hoá"),
        new(StateChanged, "Đối tượng đã đổi trạng thái"),
        new(ProviderError, "Nhà cung cấp lỗi"),
        new(DataUnreadable, "Không đọc được dữ liệu"),
        new(Bounced, "Thư trả lại"),
        new(Expired, "Đã quá hạn gửi"),
        new(ChannelOrder, "Đơn kênh bán"),
        new(HeldOrder, "Đơn tạm giữ"),
        new(UnknownResult, "Không rõ kết quả gửi"),
        new(RouteNotConfigured, "Chưa cấu hình tuyến gửi"),
    ];

    /// <summary>Hàm làm gì: tên hiển thị của mã. Tham số: <paramref name="code"/> — mã (có thể trống). Trả về: tên, mã gốc khi lạ, <c>null</c> khi trống. Tác dụng phụ: không.</summary>
    /// <param name="code">Mã lý do.</param>
    /// <returns>Tên hiển thị.</returns>
    public static string? NameOf(string? code)
    {
        if (string.IsNullOrEmpty(code))
            return null;
        foreach (var item in All)
            if (item.Key == code)
                return item.Value;
        return code;
    }

    /// <summary>Hàm làm gì: mã có thuộc danh mục không. Tham số: <paramref name="code"/>. Trả về: <c>true</c> khi thuộc. Tác dụng phụ: không.</summary>
    /// <param name="code">Mã lý do.</param>
    /// <returns>Có thuộc danh mục.</returns>
    public static bool IsKnown(string? code) => code is not null && All.Any(x => x.Key == code);
}
