using System.Text.RegularExpressions;
using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Quy tắc THUẦN của hồ sơ khách (MOD-03 · F-03-03) — nơi DUY NHẤT giữ cách chuẩn hoá họ tên / số giấy tờ / điện thoại, miền ngày sinh, dạng email và câu thông báo dùng chung giữa Thêm, Sửa, Nhập Excel, CMD-04, tìm nhanh và so trùng.
/// KHÔNG câu nào ở đây chứa giá trị cá nhân (R-03-03-61).
/// </summary>
public static partial class CustomerRules
{
    /// <summary>Câu «ô bắt buộc để trống» (R-03-03-9).</summary>
    public const string RequiredMessage = "Bắt buộc nhập";

    /// <summary>Ngày sinh ngoài miền (R-03-03-10).</summary>
    public const string BirthdayInvalidMessage = "Ngày sinh không hợp lệ";

    /// <summary>Email sai dạng (R-03-03-14).</summary>
    public const string EmailInvalidMessage = "Email không hợp lệ";

    /// <summary>Có số giấy tờ mà thiếu loại (R-03-03-22).</summary>
    public const string IdTypeRequiredMessage = "Hãy chọn loại giấy tờ";

    /// <summary>Chuỗi đã che chép từ bảng không được ghi đè số thật (A-237).</summary>
    public const string IdCardMaskedMessage = "Số giấy tờ đang bị che, hãy nhập đủ số";

    /// <summary>Có loại mà không có số (R-03-03-22).</summary>
    public const string IdTypeWithoutNumberMessage = "Không có số giấy tờ thì không chọn loại giấy tờ";

    /// <summary>Giá trị ngoài miền (giới tính, loại giấy tờ) [AI-PROPOSED].</summary>
    public const string ValueInvalidMessage = "Giá trị không hợp lệ";

    /// <summary>Quốc tịch không tồn tại [AI-PROPOSED].</summary>
    public const string NationalityInvalidMessage = "Quốc tịch không hợp lệ";

    /// <summary>Hạng khách không tồn tại / đã ngừng dùng khi chọn mới [AI-PROPOSED].</summary>
    public const string GuestClassInvalidMessage = "Hạng khách không hợp lệ";

    /// <summary>Nhân viên chăm sóc không tồn tại [AI-PROPOSED].</summary>
    public const string CareStaffInvalidMessage = "Nhân viên chăm sóc không hợp lệ";

    /// <summary>Chặn cứng khi thêm khách trùng cả số giấy tờ và quốc tịch (R-03-03-26).</summary>
    public const string DuplicateIdAndNationalityMessage = "Đã có khách trùng số giấy tờ và quốc tịch, hãy dùng hồ sơ này hoặc sửa số giấy tờ, quốc tịch đang nhập";

    /// <summary>Dữ liệu đã đổi giữa lúc mở và lúc ghi (ERR-STATE — R-03-03-32/38).</summary>
    public const string StateChangedMessage = "Dữ liệu đã thay đổi, vui lòng tải lại rồi làm lại";

    /// <summary>Hồ sơ ẩn danh hoá / đã gộp chỉ đọc (R-03-03-35) [AI-PROPOSED câu].</summary>
    public const string ReadOnlyMessage = "Hồ sơ khách đã ẩn danh hoá hoặc đã gộp, chỉ được xem";

    /// <summary>Nhãn hiển thị của hồ sơ đã ẩn danh hoá (R-03-03-35).</summary>
    public const string AnonymizedLabel = "ĐÃ ẨN DANH";

    /// <summary>Tiền tố nhãn hiển thị của hồ sơ đã bị gộp (R-03-03-35).</summary>
    public const string MergedLabel = "ĐÃ GỘP VÀO";

    /// <summary>Mốc sớm nhất của ngày sinh (R-03-03-10).</summary>
    public static readonly DateTime MinBirthday = new(1900, 1, 1);

    /// <summary>Câu «Không thể xoá vì đã có N bản ghi khác sử dụng» (R-03-03-36).</summary>
    /// <param name="count">Số bản ghi tham chiếu.</param>
    /// <returns>Câu báo.</returns>
    public static string InUseMessage(int count) => $"Không thể xoá vì đã có {count} bản ghi khác sử dụng";

    /// <summary>Câu báo vượt độ dài (R-03-03-9).</summary>
    /// <param name="max">Độ dài tối đa.</param>
    /// <returns>Câu báo.</returns>
    public static string LengthMessage(int max) => $"Tối đa {max} ký tự";

    /// <summary>
    /// Hàm làm gì: chuẩn hoá họ tên — cắt khoảng trắng hai đầu, gộp khoảng trắng liên tiếp thành một, giữ nguyên hoa thường (R-03-03-6). Tham số: <paramref name="value"/> — chữ nhập. Trả về: chữ đã chuẩn hoá (rỗng khi trống). Tác dụng phụ: không.
    /// </summary>
    /// <param name="value">Chữ nhập.</param>
    /// <returns>Họ tên chuẩn hoá.</returns>
    public static string NormalizeFullName(string? value) => value is null ? string.Empty : Whitespace().Replace(value.Trim(), " ");

    /// <summary>
    /// Hàm làm gì: chuẩn hoá số giấy tờ — chữ hoa, bỏ mọi khoảng trắng và dấu gạch ngang (R-03-03-19). Tham số: <paramref name="value"/> — chữ nhập. Trả về: số đã chuẩn hoá hoặc <c>null</c> khi trống. Tác dụng phụ: không.
    /// </summary>
    /// <param name="value">Chữ nhập.</param>
    /// <returns>Số chuẩn hoá hoặc null.</returns>
    public static string? NormalizeIdentificationCard(string? value)
    {
        if (value is null)
            return null;
        var cleaned = Whitespace().Replace(value, string.Empty).Replace("-", string.Empty).ToUpperInvariant();
        return cleaned.Length == 0 ? null : cleaned;
    }

    /// <summary>
    /// Hàm làm gì: chuẩn hoá điện thoại CHỈ để so trùng / tìm (cột lưu giữ nguyên văn — R-03-03-11/12): bỏ khoảng trắng, chấm, gạch ngang, ngoặc; <c>+84</c> đầu → <c>0</c>; <c>84</c> đầu và đúng 11 chữ số → <c>0</c>.
    /// Tham số: <paramref name="value"/> — chữ nhập. Trả về: khoá so hoặc <c>null</c> khi không còn gì. Tác dụng phụ: không.
    /// </summary>
    /// <param name="value">Chữ nhập.</param>
    /// <returns>Khoá so hoặc null.</returns>
    public static string? NormalizePhone(string? value)
    {
        if (value is null)
            return null;
        var stripped = Whitespace().Replace(value, string.Empty).Replace(".", string.Empty).Replace("-", string.Empty).Replace("(", string.Empty).Replace(")", string.Empty);
        if (stripped.StartsWith("+84", StringComparison.Ordinal))
            stripped = "0" + stripped[3..];
        else if (stripped.Length == 11 && stripped.StartsWith("84", StringComparison.Ordinal) && stripped.All(char.IsAsciiDigit))
            stripped = "0" + stripped[2..];
        return stripped.Length == 0 ? null : stripped;
    }

    /// <summary>
    /// Hàm làm gì: liệt kê các chuỗi ĐÃ BỎ ký tự phân cách mà <see cref="NormalizePhone"/> đưa về cùng khoá <paramref name="key"/> (dùng so bằng ngay trong CSDL). Tham số: <paramref name="key"/> — khoá chuẩn hoá. Trả về: danh sách biến thể. Tác dụng phụ: không.
    /// </summary>
    /// <param name="key">Khoá chuẩn hoá.</param>
    /// <returns>Biến thể.</returns>
    public static List<string> PhoneVariants(string key)
    {
        var variants = new List<string> { key };
        if (key.StartsWith('0'))
        {
            variants.Add("+84" + key[1..]);
            var national = "84" + key[1..];
            if (national.Length == 11)
                variants.Add(national);
        }
        return variants;
    }

    /// <summary>Hàm làm gì: giá trị chỉ gồm khoảng trắng coi là trống; ngược lại giữ NGUYÊN VĂN (điện thoại — R-03-03-11).</summary>
    /// <param name="value">Chữ nhập.</param>
    /// <returns>Chữ nguyên văn hoặc null.</returns>
    public static string? BlankToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    /// <summary>Hàm làm gì: cắt khoảng trắng hai đầu, rỗng ⇒ <c>null</c> (email, địa chỉ, ghi chú).</summary>
    /// <param name="value">Chữ nhập.</param>
    /// <returns>Chữ đã cắt hoặc null.</returns>
    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Hàm làm gì: ngày hôm nay theo đồng hồ ứng dụng (<c>AppClock.Now</c>; máy chủ đặt UTC+7 — A-233; R-03-03-10) — không đọc ngày hệ thống (DC-01).</summary>
    /// <returns>Ngày hôm nay.</returns>
    public static DateTime TodayVietnam() => AppClock.Now.Date;

    /// <summary>Hàm làm gì: ngày sinh trống hoặc nằm trong [1900-01-01, <paramref name="today"/>] (chỉ phần ngày — R-03-03-10).</summary>
    /// <param name="birthday">Ngày sinh.</param>
    /// <param name="today">Hôm nay UTC+7.</param>
    /// <returns>true khi hợp lệ.</returns>
    public static bool IsBirthdayValid(DateTime? birthday, DateTime today) => birthday is not { } value || (value.Date >= MinBirthday && value.Date <= today.Date);

    /// <summary>Hàm làm gì: email trống hoặc đúng dạng theo helper lõi <see cref="EmailRules"/> (R-03-03-14 — như module Partner).</summary>
    /// <param name="email">Email đã cắt.</param>
    /// <returns>true khi chấp nhận.</returns>
    public static bool IsEmailAcceptable(string? email) => string.IsNullOrWhiteSpace(email) || EmailRules.Validate(email).IsValid;

    /// <summary>Hàm làm gì: nhãn hiển thị ở danh sách — «ĐÃ GỘP VÀO …», «ĐÃ ẨN DANH» hoặc họ tên (R-03-03-35).</summary>
    /// <param name="isAnonymized">Đã ẩn danh hoá.</param>
    /// <param name="mergedIntoId">Hồ sơ giữ.</param>
    /// <param name="fullName">Họ tên đang lưu.</param>
    /// <param name="mergedIntoName">Họ tên hồ sơ giữ.</param>
    /// <returns>Nhãn.</returns>
    public static string ListName(bool isAnonymized, int? mergedIntoId, string fullName, string? mergedIntoName)
    {
        if (mergedIntoId is not null)
            return string.IsNullOrEmpty(mergedIntoName) ? MergedLabel : $"{MergedLabel} {mergedIntoName}";
        return isAnonymized ? AnonymizedLabel : fullName;
    }

    /// <summary>Hàm làm gì: hồ sơ chỉ đọc (đã ẩn danh hoá hoặc đã bị gộp — R-03-03-35).</summary>
    /// <param name="customer">Khách.</param>
    /// <returns>true khi chỉ đọc.</returns>
    public static bool IsReadOnly(Customer customer) => customer.IsAnonymized || customer.MergedIntoId is not null;

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
