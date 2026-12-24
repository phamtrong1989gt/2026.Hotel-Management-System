using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// Luật ảnh logo nhúng của khách sạn (<see cref="HotelLogoImageRules"/> — F-02-01 R-02-01-9, decisions #29): trống được; chỉ PNG / JPEG; base64 hợp lệ; ≤ 100.000 ký tự; chữ ký tệp khớp loại khai. MỘT lớp dùng chung cho kiểm khi lưu và đổi sang
/// <c>byte[]</c> lúc in. Mỗi ca bắt được MỘT đột biến: bỏ kiểm cỡ / loại / chữ ký / base64, hoặc nhận GIF · WEBP · SVG · ICO.
/// </summary>
public sealed class HotelLogoImageRulesTests
{
    private static readonly byte[] PngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x01, 0x02, 0x03];
    private static readonly byte[] JpegBytes = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46];

    internal static string Png(byte[]? bytes = null) => "data:image/png;base64," + Convert.ToBase64String(bytes ?? PngBytes);

    internal static string Jpeg(byte[]? bytes = null) => "data:image/jpeg;base64," + Convert.ToBase64String(bytes ?? JpegBytes);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\r\n\t ")]
    public void Normalize_ChiCoKhoangTrang_LaKhongCoLogo(string? value)
    {
        HotelLogoImageRules.Normalize(value).Should().BeNull();
        HotelLogoImageRules.Validate(HotelLogoImageRules.Normalize(value)).Should().BeNull("trống là hợp lệ — không bắt buộc có logo");
    }

    [Fact]
    public void Normalize_BoMoiKhoangTrangVaXuongDong_ChuoiDanNhieuDongVanDungDuoc()
    {
        var wrapped = "  " + Png()[..30] + "\r\n" + Png()[30..] + " \n";

        HotelLogoImageRules.Normalize(wrapped).Should().Be(Png());
        HotelLogoImageRules.Validate(HotelLogoImageRules.Normalize(wrapped)).Should().BeNull();
    }

    [Fact]
    public void Png_HopLe_ChapNhan()
    {
        HotelLogoImageRules.Validate(Png()).Should().BeNull();
        HotelLogoImageRules.TryDecode(Png()).Should().Equal(PngBytes);
    }

    [Fact]
    public void Jpeg_HopLe_ChapNhan()
    {
        HotelLogoImageRules.Validate(Jpeg()).Should().BeNull();
        HotelLogoImageRules.TryDecode(Jpeg()).Should().Equal(JpegBytes);
    }

    [Fact]
    public void TienToVietHoa_VanChapNhan()
        => HotelLogoImageRules.Validate("DATA:IMAGE/PNG;BASE64," + Convert.ToBase64String(PngBytes)).Should().BeNull();

    [Theory]
    [InlineData("data:image/gif;base64,R0lGODlhAQABAAAAACw=")]
    [InlineData("data:image/webp;base64,UklGRiQAAABXRUJQVlA4")]
    [InlineData("data:image/svg+xml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciLz4=")]
    [InlineData("data:image/x-icon;base64,AAABAAEAEBAAAAEAIABoBAAAFgAAACgAAAAQ")]
    [InlineData("data:image/jpg;base64,/9j/4AAQSkZJRg==")]
    [InlineData("data:text/html;base64,PGh0bWw+")]
    [InlineData("/uploads/logo.png")]
    [InlineData("https://example.com/logo.png")]
    [InlineData("iVBORw0KGgoAAAANSUhEUg==")]
    public void LoaiKhac_BiTuChoi_CauTiengViet(string value)
    {
        var error = HotelLogoImageRules.Validate(value);

        error.Should().Be(HotelLogoImageRules.WrongTypeMessage);
        error.Should().NotContain("data:").And.NotContain("MIME", because: "không hiện mã kỹ thuật cho người dùng");
        HotelLogoImageRules.TryDecode(value).Should().BeNull("sai loại ⇒ đầu trang in như cũ, không ném lỗi");
    }

    [Theory]
    [InlineData("data:image/png;base64,")]
    [InlineData("data:image/png;base64,!!!!")]
    [InlineData("data:image/png;base64,iVBORw0KGgo")]
    [InlineData("data:image/jpeg;base64,/9j/4AAQ=")]
    public void Base64Hong_BiTuChoi(string value)
    {
        HotelLogoImageRules.Validate(value).Should().Be(HotelLogoImageRules.BrokenMessage);
        HotelLogoImageRules.TryDecode(value).Should().BeNull();
    }

    [Fact]
    public void KhaiPngNhungNoiDungJpeg_BiTuChoi_ChuKyTepKhongKhop()
    {
        HotelLogoImageRules.Validate("data:image/png;base64," + Convert.ToBase64String(JpegBytes)).Should().Be(HotelLogoImageRules.BrokenMessage);
        HotelLogoImageRules.TryDecode("data:image/png;base64," + Convert.ToBase64String(JpegBytes)).Should().BeNull();
    }

    [Fact]
    public void KhaiJpegNhungNoiDungPng_BiTuChoi_ChuKyTepKhongKhop()
        => HotelLogoImageRules.Validate("data:image/jpeg;base64," + Convert.ToBase64String(PngBytes)).Should().Be(HotelLogoImageRules.BrokenMessage);

    [Fact]
    public void NoiDungKhongPhaiAnh_BiTuChoi()
        => HotelLogoImageRules.Validate("data:image/png;base64," + Convert.ToBase64String("<script>alert(1)</script>"u8.ToArray())).Should().Be(HotelLogoImageRules.BrokenMessage);

    [Fact]
    public void QuaNganHonChuKy_BiTuChoi()
        => HotelLogoImageRules.Validate("data:image/png;base64," + Convert.ToBase64String(PngBytes[..4])).Should().Be(HotelLogoImageRules.BrokenMessage);

    [Fact]
    public void Tran100000KyTu_DungTranVanKiemTiep_QuaTranLaQuaLon()
    {
        var png = new byte[PngBytes.Length];
        PngBytes.CopyTo(png, 0);
        // Payload bội của 4 gần trần: tổng 99.998 ký tự (≤ trần) hợp lệ.
        var big = new byte[74_982];
        PngBytes.CopyTo(big, 0);
        var atCap = Png(big);
        atCap.Length.Should().BeLessThanOrEqualTo(HotelLogoImageRules.MaxLength);
        HotelLogoImageRules.Validate(atCap).Should().BeNull();

        // Đúng 100.000 ký tự nhưng base64 sai độ dài ⇒ KHÔNG phải «quá lớn» (trần tính «lớn hơn»), mà là hỏng.
        HotelLogoImageRules.Validate("data:image/png;base64," + new string('A', 100_000 - 22)).Should().Be(HotelLogoImageRules.BrokenMessage);
        // 100.001 ký tự ⇒ quá lớn, kiểm TRƯỚC khi giải mã.
        HotelLogoImageRules.Validate("data:image/png;base64," + new string('A', 100_001 - 22)).Should().Be(HotelLogoImageRules.TooLargeMessage);
        HotelLogoImageRules.TryDecode("data:image/png;base64," + new string('A', 100_001 - 22)).Should().BeNull();
    }

    [Fact]
    public void TryDecode_TrongHoacNull_LaNull_KhongNemLoi()
    {
        HotelLogoImageRules.TryDecode(null).Should().BeNull();
        HotelLogoImageRules.TryDecode("").Should().BeNull();
        HotelLogoImageRules.TryDecode("   ").Should().BeNull();
    }

    [Fact]
    public void TryDecode_ChuoiLuuCoXuongDong_VanDoiDuoc()
        => HotelLogoImageRules.TryDecode(Png()[..30] + "\n" + Png()[30..]).Should().Equal(PngBytes);
}
