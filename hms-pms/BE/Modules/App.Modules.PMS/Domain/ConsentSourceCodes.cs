namespace App.Modules.PMS.Domain;

/// <summary>
/// Đổi qua lại giữa <see cref="EConsentSource"/> và CHUỖI MÃ lưu ở <c>CustomerChannelConsent.ConsentSource</c> (<c>nvarchar(30)</c>, R-03-04-10) — nơi DUY NHẤT giữ ba chuỗi mã.
/// </summary>
public static class ConsentSourceCodes
{
    /// <summary>Mã của hộp thoại đồng ý.</summary>
    public const string Dialog = "HOP_THOAI";

    /// <summary>Mã của form thêm khách.</summary>
    public const string GuestForm = "FORM_KHACH";

    /// <summary>Mã của hộp Check-in.</summary>
    public const string CheckIn = "CHECK_IN";

    /// <summary>
    /// Hàm làm gì: đổi giá trị enum sang chuỗi mã lưu CSDL. Tham số: <paramref name="source"/> — nguồn. Trả về: chuỗi mã. Tác dụng phụ: không; giá trị lạ ⇒ ném.
    /// </summary>
    /// <param name="source">Nguồn đồng ý.</param>
    /// <returns>Chuỗi mã.</returns>
    public static string ToCode(EConsentSource source) => source switch
    {
        EConsentSource.ConsentDialog => Dialog,
        EConsentSource.GuestForm => GuestForm,
        EConsentSource.CheckIn => CheckIn,
        _ => throw new ArgumentOutOfRangeException(nameof(source), source, "Nguồn đồng ý không có mã lưu."),
    };

    /// <summary>
    /// Hàm làm gì: đổi chuỗi mã đã lưu sang enum. Tham số: <paramref name="code"/> — chuỗi mã. Trả về: giá trị enum; chuỗi lạ ⇒ ném (CHECK của CSDL chỉ cho ba mã). Tác dụng phụ: không.
    /// </summary>
    /// <param name="code">Chuỗi mã.</param>
    /// <returns>Nguồn đồng ý.</returns>
    public static EConsentSource FromCode(string code) => code switch
    {
        Dialog => EConsentSource.ConsentDialog,
        GuestForm => EConsentSource.GuestForm,
        CheckIn => EConsentSource.CheckIn,
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, "Mã nguồn đồng ý không hợp lệ."),
    };
}
