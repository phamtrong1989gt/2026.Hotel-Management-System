using System.Text;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật của ảnh logo nhúng của khách sạn (<c>Hotel.LogoImage</c> — F-02-01 R-02-01-9, decisions #29): MỘT chỗ dùng chung cho KIỂM KHI LƯU (lệnh Thêm / Sửa) và cho ĐỔI SANG <c>byte[]</c> LÚC IN (đầu trang báo cáo của Report Service).
/// Chỉ nhận chuỗi <c>data:image/png;base64,…</c> hoặc <c>data:image/jpeg;base64,…</c>; phần sau dấu phẩy là base64 hợp lệ; chuỗi tối đa <see cref="MaxLength"/> ký tự (≈ 75 KB ảnh); chữ ký tệp khớp loại khai
/// (PNG <c>89 50 4E 47 0D 0A 1A 0A</c>, JPEG <c>FF D8 FF</c>). Loại khác (GIF, WEBP, SVG, ICO — ô chọn ảnh của khung vẫn cho chọn) bị từ chối. KHÔNG giải mã bằng thư viện ảnh (chỉ đọc tám byte đầu).
/// </summary>
public static class HotelLogoImageRules
{
    /// <summary>Trần độ dài chuỗi (ký tự) — khớp trần mặc định của ô chọn ảnh ở giao diện (≈ 75 KB ảnh).</summary>
    public const int MaxLength = 100_000;

    /// <summary>Câu báo khi ảnh quá lớn.</summary>
    public const string TooLargeMessage = "Ảnh logo quá lớn (tối đa khoảng 75 KB), hãy chọn ảnh nhỏ hơn";

    /// <summary>Câu báo khi ảnh không phải PNG / JPG (GIF, WEBP, SVG, ICO hoặc chuỗi lạ).</summary>
    public const string WrongTypeMessage = "Logo chỉ nhận ảnh PNG hoặc JPG";

    /// <summary>Câu báo khi base64 hỏng hoặc nội dung không đúng loại ảnh khai.</summary>
    public const string BrokenMessage = "Ảnh logo không đọc được hoặc không đúng định dạng PNG / JPG, hãy chọn lại ảnh";

    private const string PngPrefix = "data:image/png;base64,";
    private const string JpegPrefix = "data:image/jpeg;base64,";
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];

    /// <summary>
    /// Hàm làm gì: chuẩn hoá ô logo trước khi kiểm / lưu — chỉ có khoảng trắng / xuống dòng ⇒ <c>null</c> (không có logo); ngược lại BỎ MỌI khoảng trắng và xuống dòng (chuỗi dán nhiều dòng vẫn dùng được; lưu một dạng duy nhất).
    /// Tham số: <paramref name="value"/> — chuỗi gửi lên. Trả về: chuỗi gọn hoặc <c>null</c>. Tác dụng phụ: không.
    /// </summary>
    /// <param name="value">Chuỗi logo thô.</param>
    /// <returns>Chuỗi đã chuẩn hoá hoặc <c>null</c>.</returns>
    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var compact = new StringBuilder(value.Length);
        foreach (var ch in value)
            if (!char.IsWhiteSpace(ch)) compact.Append(ch);
        return compact.ToString();
    }

    /// <summary>
    /// Hàm làm gì: kiểm ảnh khi LƯU. Tham số: <paramref name="value"/> — chuỗi đã chuẩn hoá (<see cref="Normalize"/>); <c>null</c> = không logo. Trả về: <c>null</c> khi hợp lệ (kể cả trống); ngược lại câu tiếng Việt cho người dùng
    /// (không lộ mã kỹ thuật). Tác dụng phụ: không.
    /// </summary>
    /// <param name="value">Chuỗi logo đã chuẩn hoá.</param>
    /// <returns>Câu lỗi hoặc <c>null</c>.</returns>
    public static string? Validate(string? value)
    {
        if (value is null) return null;
        TryParse(value, out _, out var error);
        return error;
    }

    /// <summary>
    /// Hàm làm gì: đổi chuỗi lưu sang <c>byte[]</c> LÚC IN. Tham số: <paramref name="value"/> — chuỗi đọc từ CSDL. Trả về: byte ảnh; <c>null</c> khi trống HOẶC sai định dạng (không ném lỗi — đầu trang in như cũ). Tác dụng phụ: không.
    /// </summary>
    /// <param name="value">Chuỗi logo đã lưu.</param>
    /// <returns>Byte ảnh hoặc <c>null</c>.</returns>
    public static byte[]? TryDecode(string? value)
    {
        var compact = Normalize(value);
        return compact is not null && TryParse(compact, out var bytes, out _) ? bytes : null;
    }

    /// <summary>Phân tích chuỗi đã chuẩn hoá: thành công ⇒ <paramref name="bytes"/> có dữ liệu, <paramref name="error"/> null; thất bại ⇒ câu lỗi.</summary>
    private static bool TryParse(string value, out byte[] bytes, out string? error)
    {
        bytes = [];
        if (value.Length > MaxLength)
        {
            error = TooLargeMessage;
            return false;
        }

        byte[] signature;
        string payload;
        if (value.StartsWith(PngPrefix, StringComparison.OrdinalIgnoreCase))
        {
            signature = PngSignature;
            payload = value[PngPrefix.Length..];
        }
        else if (value.StartsWith(JpegPrefix, StringComparison.OrdinalIgnoreCase))
        {
            signature = JpegSignature;
            payload = value[JpegPrefix.Length..];
        }
        else
        {
            error = WrongTypeMessage;
            return false;
        }

        // base64 chuẩn (có đệm =) — Convert.TryFromBase64String chấp nhận đúng dạng này; đệm sai / ký tự lạ ⇒ false.
        var buffer = new byte[(payload.Length / 4 + 1) * 3];
        if (payload.Length == 0 || !Convert.TryFromBase64String(payload, buffer, out var written) || written < signature.Length)
        {
            error = BrokenMessage;
            return false;
        }

        if (!buffer.AsSpan(0, signature.Length).SequenceEqual(signature))
        {
            error = BrokenMessage;
            return false;
        }

        bytes = buffer.AsSpan(0, written).ToArray();
        error = null;
        return true;
    }
}
