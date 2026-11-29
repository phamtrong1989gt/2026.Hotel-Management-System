using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.EInvoiceProvider;

/// <summary>Hàm thuần: địa chỉ https (R-09-04-4), khoảng hiệu lực (R-09-04-11), bản khai báo bộ chuyển đổi (R-09-04-8, -26).</summary>
public sealed class EInvoiceProviderRulesTests
{
    [Theory]
    [InlineData("https://api.example.test", EInvoiceEnvironment.That, null)]
    [InlineData("HTTPS://api.example.test/path", EInvoiceEnvironment.Thu, null)]
    [InlineData("http://localhost:5000/api", EInvoiceEnvironment.Thu, null)]
    [InlineData("http://127.0.0.1", EInvoiceEnvironment.Thu, null)]
    [InlineData("http://localhost", EInvoiceEnvironment.That, "ENDPOINT_NOT_HTTPS")]
    [InlineData("http://api.example.test", EInvoiceEnvironment.Thu, "ENDPOINT_NOT_HTTPS")]
    [InlineData("http://localhost.example.test", EInvoiceEnvironment.Thu, "ENDPOINT_NOT_HTTPS")]
    [InlineData("http://127.0.0.1.example.test", EInvoiceEnvironment.Thu, "ENDPOINT_NOT_HTTPS")]
    [InlineData("ftp://api.example.test", EInvoiceEnvironment.Thu, "ENDPOINT_NOT_HTTPS")]
    [InlineData("api.example.test", EInvoiceEnvironment.Thu, "ENDPOINT_NOT_HTTPS")]
    [InlineData("https://", EInvoiceEnvironment.Thu, "ENDPOINT_NOT_HTTPS")]
    [InlineData("https://api example.test", EInvoiceEnvironment.Thu, "ENDPOINT_NOT_HTTPS")]
    [InlineData("https://user:pass@api.example.test", EInvoiceEnvironment.Thu, "ENDPOINT_HAS_CREDENTIALS")]
    [InlineData("http://localhost@evil.example.test", EInvoiceEnvironment.Thu, "ENDPOINT_HAS_CREDENTIALS")]
    public void DiaChi(string endpoint, EInvoiceEnvironment environment, string? code)
    {
        // Lấy mã RA BIẾN trước: «?.Code.Should()» nối liền sẽ bỏ qua cả khẳng định khi kết quả null (test mù).
        var actual = EInvoiceProviderRules.CheckEndpoint(endpoint, environment)?.Code;

        actual.Should().Be(code);
    }

    [Fact]
    public void DiaChi_HopLe_KhongTraLoi_NhanTrongTinhLaThu()
    {
        EInvoiceProviderRules.CheckEndpoint("http://localhost", null).Should().BeNull();
        EInvoiceProviderRules.CheckEndpoint("https://api.example.test", EInvoiceEnvironment.That).Should().BeNull();
    }

    [Fact]
    public void KhoangNuaMo_ChamMepKhongGiao()
    {
        var a = new DateTime(2026, 1, 1);
        var b = new DateTime(2026, 6, 1);
        EInvoiceProviderRules.Overlaps(a, b, b, null).Should().BeFalse();
        EInvoiceProviderRules.Overlaps(b, null, a, b).Should().BeFalse();
        EInvoiceProviderRules.Overlaps(a, null, b, null).Should().BeTrue();
        EInvoiceProviderRules.Overlaps(a, b.AddSeconds(1), b, null).Should().BeTrue();
        EInvoiceProviderRules.IsEffective(true, a, b, a).Should().BeTrue();
        EInvoiceProviderRules.IsEffective(true, a, b, b).Should().BeFalse();
        EInvoiceProviderRules.IsEffective(false, a, null, b).Should().BeFalse();
    }

    [Fact]
    public void MocGio_DoiVeGioVietNam_CatPhanLeGiay()
    {
        var utc = new DateTime(2026, 1, 1, 0, 0, 0, 500, DateTimeKind.Utc);
        var vietnam = EInvoiceProviderRules.ToVietnamSecond(utc);
        vietnam.Should().Be(new DateTime(2026, 1, 1, 7, 0, 0));
        vietnam.Kind.Should().Be(DateTimeKind.Unspecified);
        EInvoiceProviderRules.SameMoment(new DateTime(2026, 1, 1, 7, 0, 0).AddTicks(1234), vietnam).Should().BeTrue();
        EInvoiceProviderRules.SameMoment(null, vietnam).Should().BeFalse();
        EInvoiceProviderRules.SameMoment(null, null).Should().BeTrue();
    }

    [Fact]
    public void BoChuyenDoi_DungBaBo_DanhSachKhoaVaMacDinh()
    {
        EInvoiceProviderAdapters.All.Select(x => x.ProviderCode).Should().Equal("MINVOICE", "FAST", "VIETTEL");
        EInvoiceProviderAdapters.All.Should().OnlyContain(x => x.RequiresUsername && x.RequiresSecret);
        Keys("MINVOICE").Should().Equal("MaDvcs*", "AccountTaxCode*");
        Keys("FAST").Should().Equal("ProxyCode*", "ClientCode*", "UnitCode*", "CustomerCode*=KVL", "AccountTaxCode*");
        Keys("VIETTEL").Should().Equal("AccountTaxCode*", "InvoiceTypeCode=1");
        EInvoiceProviderAdapters.Find("minvoice").Should().BeNull("mã chọn trong danh sách, so đúng chữ");

        static IEnumerable<string> Keys(string code)
            => EInvoiceProviderAdapters.Find(code)!.Keys.Select(x => x.KeyName + (x.IsRequired ? "*" : "") + (x.DefaultValue is null ? "" : "=" + x.DefaultValue));
    }

    [Fact]
    public void BangKhaNang_Du20Muc_KhongCoKCThiKhongDuocKhaiCo()
    {
        foreach (var adapter in EInvoiceProviderAdapters.All)
        {
            adapter.Capabilities.Select(x => x.Code).Should().Equal(
                "1", "2", "3a", "3b", "3c", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13", "14", "15", "16", "17", "18", "19", "20");
            adapter.Capabilities.Where(x => x.Evidence == "KC").Should().OnlyContain(x => x.IsSupported == false);
        }
        Cap("MINVOICE", "17").Should().BeTrue();
        Cap("FAST", "17").Should().BeFalse();
        Cap("VIETTEL", "3a").Should().BeFalse();
        EInvoiceProviderAdapters.Find("MINVOICE")!.SupportsConnectionTest.Should().BeTrue();
        EInvoiceProviderAdapters.Find("FAST")!.SupportsConnectionTest.Should().BeFalse();

        static bool? Cap(string provider, string code) => EInvoiceProviderAdapters.Find(provider)!.Capabilities.Single(x => x.Code == code).IsSupported;
    }

    [Fact]
    public void ThayDoiBiMat_ToStringKhongInGiaTri()
        => EInvoiceSecretChange.Replace("ApiSecret", EInvoiceRig.Secret).ToString().Should().Be("ApiSecret: Replace");
}
