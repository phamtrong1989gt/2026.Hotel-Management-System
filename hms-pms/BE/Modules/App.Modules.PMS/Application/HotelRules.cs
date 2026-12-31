using System.Text.RegularExpressions;

namespace App.Modules.PMS.Application;

/// <summary>
/// Các LUẬT THUẦN (không CSDL, không DI) của khách sạn mà dịch vụ dùng chung cho Thêm và Sửa: kiểm chéo cứng (R-02-01-19), tính CẢNH BÁO MỀM (R-02-01-7, 8 — MST / email / điện thoại; R-02-01-53 gộp danh sách) và các câu thông báo dùng nhiều nơi.
/// Miền giá trị từng trường (R-02-01-12…23) do DataAnnotations của lệnh kiểm ở MVC; ở đây CHỈ còn phần liên trường không biểu diễn được bằng thuộc tính.
/// </summary>
public static class HotelRules
{
    /// <summary>Câu CHẶN Ngừng sử dụng khi kết nối kênh bán đang bật (R-02-01-38) — nguyên văn của nguồn.</summary>
    public const string ChannelSyncOnMessage = "Hãy tắt kết nối kênh bán trước khi ngừng sử dụng khách sạn";

    /// <summary>Câu CHẶN BẬT kết nối kênh bán khi khách sạn đang Ngừng sử dụng (PRD 5.6 «để tắt», R-02-01-38; dev chốt 2026-12-03 A-145) [AI-PROPOSED: chữ do AI soạn — nguồn chỉ nói «dùng được khi Ngừng sử dụng để tắt»].</summary>
    public const string ChannelSyncInactiveMessage = "Khách sạn đang Ngừng sử dụng — chỉ được tắt kết nối kênh bán, hãy bật lại khách sạn trước";

    /// <summary>Câu CHẶN BẬT kết nối kênh bán khi phần mềm chưa nối thật được với kênh (<see cref="ChannelConnectionOptions"/>; R-02-01-40, dev chốt 2026-12-29 A-251).</summary>
    public const string ChannelSyncUnavailableMessage = "Máy chủ chưa có tài khoản Hotel Link nên chưa bật được. Liên hệ người quản trị máy chủ.";

    /// <summary>Câu cảnh báo mềm: mã số thuế không đủ 10 / 13 chữ số (R-02-01-7) — nguyên văn của nguồn.</summary>
    public const string TaxCodeWarning = "Mã số thuế không đủ 10 hoặc 13 chữ số, hãy kiểm tra lại";

    /// <summary>Câu cảnh báo mềm: email sai dạng (R-02-01-8).</summary>
    public const string EmailWarning = "Email không đúng dạng";

    /// <summary>Câu cảnh báo mềm: điện thoại sai dạng (R-02-01-8).</summary>
    public const string PhoneWarning = "Số điện thoại không đúng dạng";

    /// <summary>Câu cảnh báo mềm khi ĐỔI Code của khách sạn đã có (R-02-01-5): đổi mã là nối sang đơn vị khác nên vai trò gắn theo «{mã vai trò}-{mã đơn vị}» đổi theo.</summary>
    public const string CodeChangeWarning = "Đổi mã khách sạn là nối khách sạn sang đơn vị khác: vai trò gắn theo {mã vai trò}-{mã đơn vị} sẽ đổi theo, người đang dùng đơn vị cũ mất ngữ cảnh khách sạn";

    /// <summary>Mã đơn vị CẤP CÔNG TY do bộ cài đặt tạo ở SSO (script sso-065: nơi quản trị làm việc khi chưa chọn khách sạn) — không gắn khách sạn (R-02-01-4; dev chốt 2026-12-28).</summary>
    public const string CompanyDepartmentCode = "HO";

    /// <summary>Câu từ chối khi chọn đơn vị cấp công ty cho khách sạn (R-02-01-4) [AI-PROPOSED: chữ do AI soạn].</summary>
    public const string CompanyDepartmentMessage = "Đơn vị «HO» là cấp công ty, không gắn khách sạn — hãy chọn đơn vị của khách sạn";

    private static readonly Regex EmailShape = new(@"^[^@\s]+@[^@\s]+\.[^@\s.]+$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex PhoneShape = new(@"^[0-9+\s.\-]+$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>Hàm làm gì: mã có phải đơn vị cấp công ty không (bỏ khoảng trắng đầu / cuối, không phân biệt hoa thường). Tham số: <paramref name="code"/> — mã đơn vị. Trả về: <c>true</c> khi đúng. Tác dụng phụ: không.</summary>
    /// <param name="code">Mã đơn vị.</param>
    /// <returns><c>true</c> khi là đơn vị cấp công ty.</returns>
    public static bool IsCompanyDepartment(string code) => string.Equals(code.Trim(), CompanyDepartmentCode, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Hàm làm gì: kiểm CHÉO cứng: <c>GateRunTimeoutSeconds</c> HIỆU LỰC (trống tính 60) KHÔNG nhỏ hơn <c>GateCheckTimeoutSeconds</c> HIỆU LỰC (trống tính 15), kể cả khi chỉ sửa CF-12 (R-02-01-19). Tham số: <paramref name="input"/> — trường đã chuẩn hoá.
    /// Trả về: (tên trường, thông điệp) khi sai; <c>null</c> khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="input">Các trường chung đã chuẩn hoá.</param>
    /// <returns>Lỗi hoặc <c>null</c>.</returns>
    public static (string Field, string Message)? CrossCheck(HotelInput input)
        => input.EffectiveGateRunTimeoutSeconds < input.EffectiveGateCheckTimeoutSeconds
            ? (nameof(HotelInput.GateRunTimeoutSeconds), $"Thời hạn cả lần chạy phải không nhỏ hơn thời hạn mỗi kiểm tra [{input.EffectiveGateCheckTimeoutSeconds}] giây")
            : null;

    /// <summary>
    /// Hàm làm gì: kiểm ảnh logo nhúng khi LƯU (R-02-01-9, decisions #29): trống được; có thì đúng PNG / JPEG, base64 hợp lệ, ≤ 100.000 ký tự, chữ ký tệp khớp loại — lệnh dùng chung <see cref="HotelLogoImageRules"/> với lúc in. Từ chối CỨNG (không phải cảnh báo mềm).
    /// Tham số: <paramref name="input"/> — các trường chung đã chuẩn hoá. Trả về: (tên trường, câu tiếng Việt) khi sai; <c>null</c> khi hợp lệ / trống. Tác dụng phụ: không.
    /// </summary>
    /// <param name="input">Các trường chung đã chuẩn hoá.</param>
    /// <returns>Lỗi hoặc <c>null</c>.</returns>
    public static (string Field, string Message)? LogoImageCheck(HotelInput input)
        => HotelLogoImageRules.Validate(input.LogoImage) is { } message ? (nameof(HotelInput.LogoImage), message) : null;

    /// <summary>
    /// Hàm làm gì: tính các CẢNH BÁO MỀM của lần lưu (MST, email, điện thoại) — mỗi cảnh báo một câu, theo thứ tự trường trên giao diện. Tham số: <paramref name="input"/> — trường đã chuẩn hoá. Trả về: danh sách cảnh báo (rỗng = không có).
    /// Tác dụng phụ: không.
    /// </summary>
    /// <param name="input">Các trường chung đã chuẩn hoá.</param>
    /// <returns>Các câu cảnh báo mềm.</returns>
    public static List<string> SoftWarnings(HotelInput input)
    {
        var warnings = new List<string>();
        if (!IsPlausibleTaxCode(input.TaxCode)) warnings.Add(TaxCodeWarning);
        if (input.Phone is not null && !PhoneShape.IsMatch(input.Phone)) warnings.Add(PhoneWarning);
        if (input.Email is not null && !EmailShape.IsMatch(input.Email)) warnings.Add(EmailWarning);
        return warnings;
    }

    /// <summary>
    /// Hàm làm gì: mã số thuế có «đủ» không — sau khi bỏ khoảng trắng và gạch nối phải gồm ĐÚNG 10 hoặc 13 chữ số (R-02-01-7). Tham số: <paramref name="taxCode"/> — mã số thuế. Trả về: <c>true</c> khi đủ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="taxCode">Mã số thuế.</param>
    /// <returns><c>true</c> khi đúng 10 hoặc 13 chữ số.</returns>
    public static bool IsPlausibleTaxCode(string taxCode)
    {
        var compact = new string(taxCode.Where(c => !char.IsWhiteSpace(c) && c != '-').ToArray());
        return compact.Length is 10 or 13 && compact.All(char.IsAsciiDigit);
    }

    /// <summary>
    /// Hàm làm gì: gộp các cảnh báo thành MỘT thông điệp, MỖI DÒNG MỘT cảnh báo (khuôn trả danh sách cảnh báo mềm — PRD Hotel 9.6 / Q5). Tham số: <paramref name="warnings"/> — danh sách cảnh báo. Trả về: chuỗi nhiều dòng. Tác dụng phụ: không.
    /// </summary>
    /// <param name="warnings">Các câu cảnh báo.</param>
    /// <returns>Thông điệp nhiều dòng.</returns>
    public static string JoinWarnings(IEnumerable<string> warnings) => string.Join("\n", warnings);
}
