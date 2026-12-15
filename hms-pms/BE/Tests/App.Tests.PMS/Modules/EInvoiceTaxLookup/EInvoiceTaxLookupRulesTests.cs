using System.Net;
using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Tests.PMS.Modules.EInvoiceTaxLookup;

/// <summary>Luật thuần của tra cứu mã số thuế (#41): chặn địa chỉ nội bộ, chỉ https, mã số thuế, khoá không lộ.</summary>
public sealed class EInvoiceTaxLookupRulesTests
{
    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("10.1.2.3")]
    [InlineData("172.16.0.1")]
    [InlineData("192.168.1.1")]
    [InlineData("169.254.169.254")]
    [InlineData("100.64.0.1")]
    [InlineData("0.0.0.0")]
    [InlineData("::1")]
    [InlineData("fe80::1")]
    [InlineData("fc00::1")]
    [InlineData("::ffff:10.0.0.1")]
    [InlineData("64:ff9b::a00:1")]
    [InlineData("2002:a00:1::1")]
    [InlineData("::10.0.0.1")]
    public void DiaChiNoiBo_BiChan(string address) => Assert.False(EInvoiceTaxLookupAddressRules.IsAllowedTarget(IPAddress.Parse(address)));

    [Theory]
    [InlineData("8.8.8.8")]
    [InlineData("2404:6800:4005:80a::200e")]
    public void DiaChiCongKhai_DuocPhep(string address) => Assert.True(EInvoiceTaxLookupAddressRules.IsAllowedTarget(IPAddress.Parse(address)));

    [Theory]
    [InlineData("http://api.example.com/{mst}")]
    [InlineData("https://127.0.0.1/{mst}")]
    [InlineData("https://[::1]/{mst}")]
    [InlineData("https://169.254.169.254/latest/{mst}")]
    [InlineData("https://localhost/{mst}")]
    [InlineData("file:///c:/{mst}")]
    public async Task BoGoiThat_TuChoiTruocKhiNoi(string url)
    {
        using var http = new EInvoiceTaxLookupHttp();

        var result = await http.SendAsync(new EInvoiceTaxLookupHttpRequest(EInvoiceTaxLookupMethod.Get, EInvoiceTaxLookupRules.BuildUrl(url, "0101234567"), null, [], 5), CancellationToken.None);

        Assert.False(result.Ok);
        Assert.Equal(0, result.Status);
        Assert.Equal(EInvoiceTaxLookupRules.MsgBlocked, result.Error);
    }

    [Theory]
    [InlineData("https://api.example.com/{mst}", true)]
    [InlineData("http://api.example.com/{mst}", false)]
    [InlineData("https://user:pass@api.example.com/{mst}", false)]
    [InlineData("khong phai dia chi", false)]
    public void ChiNhanDiaChiHttps(string url, bool expected) => Assert.Equal(expected, EInvoiceTaxLookupRules.IsHttpsUrl(url));

    [Fact]
    public void ChoDienMaSoThue_KhongDuocNamTrongTenMayChu()
    {
        Assert.False(EInvoiceTaxLookupRules.IsSlotOutsideHost("https://{mst}.example.com/x"));
        Assert.True(EInvoiceTaxLookupRules.IsSlotOutsideHost("https://api.example.com/x?mst={mst}"));
    }

    [Theory]
    [InlineData("0101234567", true)]
    [InlineData("0101234567-001", true)]
    [InlineData("0101234567001", true)]
    [InlineData("010123456", false)]
    [InlineData("0101234567/../x", false)]
    [InlineData("0101234567&a=1", false)]
    [InlineData("", false)]
    public void MaSoThue_KiemDinhDang(string taxCode, bool ok)
        => Assert.Equal(ok, EInvoiceTaxLookupRules.CheckTaxCode(EInvoiceTaxLookupRules.NormalizeTaxCode(taxCode)) is null);

    [Fact]
    public void MaSoThue_DuocMaHoaKhiGhepVaoDiaChiVaNoiDung()
    {
        Assert.Equal("https://a.vn/x?m=1%26b%3D2", EInvoiceTaxLookupRules.BuildUrl("https://a.vn/x?m={mst}", "1&b=2"));
        var body = EInvoiceTaxLookupRules.BuildBody("{\"m\":\"{mst}\"}", "1\",\"x\":\"2");
        using var json = System.Text.Json.JsonDocument.Parse(body!);
        Assert.Single(json.RootElement.EnumerateObject());
    }

    [Fact]
    public void Khoa_DoiMayChu_PhaiNhapLai_VaKhongNamTrongCauLoi()
    {
        var stored = new List<EInvoiceTaxLookupHeader> { new("x-api-key", "SECRET-key-123") };

        var kept = EInvoiceTaxLookupRules.MergeHeaders([("x-api-key", null)], stored);
        var lost = EInvoiceTaxLookupRules.MergeHeaders([("x-api-key", "")], []);
        var bad = EInvoiceTaxLookupRules.MergeHeaders([("x-api-key", "SECRET-key-123\r\nHost: evil")], []);

        Assert.Equal("SECRET-key-123", Assert.Single(kept.Headers!).Value);
        Assert.NotNull(lost.Error);
        Assert.NotNull(bad.Error);
        Assert.DoesNotContain("SECRET", bad.Error);
        Assert.False(EInvoiceTaxLookupRules.SameOrigin("https://a.vn/{mst}", "https://b.vn/{mst}"));
        Assert.True(EInvoiceTaxLookupRules.SameOrigin("https://a.vn/{mst}", "https://A.vn/khac/{mst}"));
        Assert.Equal("x-api-key", stored[0].ToString());
        Assert.Equal("{\"k\":\"***\"}", EInvoiceTaxLookupRules.Redact("{\"k\":\"SECRET-key-123\"}", stored));
    }
    [Theory]
    [InlineData("::ffff:0:8.8.8.8")]                 // SIIT (RFC 6145): IPv4 công khai bọc ở phần đuôi
    [InlineData("::ffff:0:a00:1")]                   // SIIT bọc 10.0.0.1
    [InlineData("2404:6800::5efe:8.8.8.8")]          // ISATAP (RFC 5214)
    [InlineData("2404:6800::200:5efe:8.8.8.8")]      // ISATAP có bit u/l
    [InlineData("168.63.129.16")]                    // wire server của Azure
    [InlineData("::ffff:168.63.129.16")]             // ... bọc IPv4-mapped
    public void DangBocIPv4VaDiaChiNenTang_BiChan_DuLoiCoiLaCongKhai(string address)
    {
        var ip = IPAddress.Parse(address);

        Assert.False(EInvoiceTaxLookupAddressRules.IsAllowedTarget(ip));
    }

    [Theory]
    [InlineData("::ffff:0:8.8.8.8")]
    [InlineData("2404:6800::5efe:8.8.8.8")]
    [InlineData("168.63.129.16")]
    public void DiaChiLoiCoiLaCongKhai_NenLuatCuaPMSLaLopChanDuyNhat(string address)
        => Assert.True(SsrfGuard.IsPublicAddress(IPAddress.Parse(address)));

    [Theory]
    [InlineData("https://api.example.com/{mst}", true)]
    [InlineData("https://api.example.com./{mst}", true)]
    [InlineData("https://tra-cuu.vidu.vn:8443/x/{mst}", true)]
    [InlineData("https://xn--bcher-kva.example/{mst}", true)]
    [InlineData("https://127.0.0.1/{mst}", false)]
    [InlineData("https://[::1]/{mst}", false)]
    [InlineData("https://[2404:6800::1]/{mst}", false)]
    [InlineData("https://8.8.8.8/{mst}", false)]
    [InlineData("https://2130706433/{mst}", false)]
    [InlineData("https://0x7f.1/{mst}", false)]
    [InlineData("https://localhost/{mst}", false)]
    [InlineData("https://LOCALHOST./{mst}", false)]
    [InlineData("https://app.localhost/{mst}", false)]
    [InlineData("https://intranet/{mst}", false)]
    [InlineData("https://may-chu-noi-bo/{mst}", false)]
    [InlineData("https://api.local/{mst}", false)]
    [InlineData("https://db.internal/{mst}", false)]
    [InlineData("https://nas.lan/{mst}", false)]
    [InlineData("https://a.b.corp/{mst}", false)]
    [InlineData("https://999.999.0.1/{mst}", false)]
    public void TenMayChu_ChiNhanTenMienCongKhai_KhongIPVietThangKhongTenNoiBo(string url, bool expected)
        => Assert.Equal(expected, EInvoiceTaxLookupRules.IsPublicHostName(url));

    [Theory]
    [InlineData("https://api.example.com/{mst}", true)]
    [InlineData("https://api.example.com:443/{mst}", true)]
    [InlineData("https://api.example.com:8443/{mst}", true)]
    [InlineData("https://api.example.com:8080/{mst}", false)]
    [InlineData("https://api.example.com:444/{mst}", false)]
    [InlineData("https://api.example.com:22/{mst}", false)]
    [InlineData("https://api.example.com:6379/{mst}", false)]
    public void Cong_ChiNhan443Va8443(string url, bool expected) => Assert.Equal(expected, EInvoiceTaxLookupRules.IsAllowedPort(url));

    [Theory]
    [InlineData("https://a.vn/x/{mst}", "https://a.vn/x/{mst}", true)]
    [InlineData("https://a.vn/x/{mst}", "  https://a.vn/x/{mst}  ", true)]
    [InlineData("https://a.vn/x/{mst}", "https://a.vn/y/{mst}", false)]            // đổi đường dẫn
    [InlineData("https://a.vn/x/{mst}", "https://a.vn/x/{mst}?k=1", false)]        // thêm tham số
    [InlineData("https://a.vn/x/{mst}", "https://a.vn:8443/x/{mst}", false)]       // đổi cổng
    [InlineData("https://a.vn/x/{mst}", "http://a.vn/x/{mst}", false)]             // đổi giao thức
    [InlineData("https://a.vn/x/{mst}", "https://A.VN/x/{mst}", false)]            // host viết hoa — vẫn coi là lời gọi khác, nhập lại khoá
    [InlineData("https://a.vn/x/{mst}", "https://a.vn./x/{mst}", false)]           // dấu chấm cuối
    [InlineData("https://a.vn/x/{mst}", "https://b.vn/x/{mst}", false)]            // đổi máy chủ
    public void CungLoiGoi_ChiKhiDiaChiGiongTungKyTu(string stored, string now, bool expected)
        => Assert.Equal(expected, EInvoiceTaxLookupRules.SameCall(EInvoiceTaxLookupMethod.Get, stored, null, EInvoiceTaxLookupMethod.Get, now, null));

    [Fact]
    public void CungLoiGoi_DoiCachGoiHoacNoiDungGui_LaLoiGoiKhac()
    {
        const string url = "https://a.vn/x/{mst}";

        Assert.True(EInvoiceTaxLookupRules.SameCall(EInvoiceTaxLookupMethod.Post, url, "{\"m\":\"{mst}\"}", EInvoiceTaxLookupMethod.Post, url, " {\"m\":\"{mst}\"} "));
        Assert.False(EInvoiceTaxLookupRules.SameCall(EInvoiceTaxLookupMethod.Get, url, null, EInvoiceTaxLookupMethod.Post, url, null));
        Assert.False(EInvoiceTaxLookupRules.SameCall(EInvoiceTaxLookupMethod.Post, url, "{\"m\":\"{mst}\"}", EInvoiceTaxLookupMethod.Post, url, "{\"m\":\"{mst}\",\"x\":1}"));
        Assert.False(EInvoiceTaxLookupRules.SameCall(EInvoiceTaxLookupMethod.Post, url, null, EInvoiceTaxLookupMethod.Post, url, "{\"m\":\"{mst}\"}"));
        Assert.True(EInvoiceTaxLookupRules.SameCall(EInvoiceTaxLookupMethod.Post, url, "  ", EInvoiceTaxLookupMethod.Post, url, null));
    }

    [Theory]
    [InlineData("https://a.vn/{mst}", "https://a.vn/khac/{mst}?k=1", true)]
    [InlineData("https://a.vn/{mst}", "https://A.VN/{mst}", true)]
    [InlineData("https://a.vn/{mst}", "https://a.vn:8443/{mst}", false)]           // cổng
    [InlineData("https://a.vn/{mst}", "http://a.vn/{mst}", false)]                 // giao thức
    [InlineData("https://a.vn/{mst}", "https://a.vn./{mst}", false)]               // dấu chấm cuối
    [InlineData("https://a.vn/{mst}", "https://a.vn:443/{mst}", true)]             // cổng mặc định viết rõ
    [InlineData("https://b\u00fccher.example/{mst}", "https://xn--bcher-kva.example/{mst}", false)]  // dạng Unicode và punycode KHÔNG coi là một — thà bắt nhập lại khoá còn hơn gửi nhầm
    [InlineData("https://xn--bcher-kva.example/{mst}", "https://xn--bcher-kvb.example/{mst}", false)]
    public void CungNoiDen_CongGiaoThucDauChamCuoiPunycode(string left, string right, bool expected)
        => Assert.Equal(expected, EInvoiceTaxLookupRules.SameOrigin(left, right));
}
