using System.Net;
using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.EInvoiceTaxLookup;

/// <summary>
/// Lớp gọi ra ngoài của nguồn tra cứu (#41) với DNS và kết nối TCP được TIÊM: chống DNS-rebinding (lượt phân giải đầu công khai, lượt hai trỏ về máy mình ⇒ không nối),
/// chỉ nối tới đúng địa chỉ đã kiểm, chỉ cổng 443 / 8443, chặn IP viết thẳng và IPv6 bọc IPv4 — không chạm mạng thật.
/// </summary>
public sealed class EInvoiceTaxLookupHttpTests
{
    private static readonly IPAddress Public = IPAddress.Parse("8.8.8.8");

    /// <summary>Kịch bản: lượt phân giải thứ i trả <c>Answers[min(i, cuối)]</c>; mọi lượt nối được ghi lại, luồng trả về là luồng rỗng (bắt tay TLS sẽ hỏng ngay).</summary>
    private sealed class Script(params IPAddress[][] answers)
    {
        public int Resolves { get; private set; }

        public List<(IPAddress Address, int Port)> Connects { get; } = [];

        public Task<IPAddress[]> Resolve(string host, CancellationToken ct) => Task.FromResult(answers[Math.Min(Resolves++, answers.Length - 1)]);

        public ValueTask<Stream> Connect(IPAddress address, int port, CancellationToken ct)
        {
            Connects.Add((address, port));
            return ValueTask.FromResult<Stream>(new MemoryStream());
        }

        public EInvoiceTaxLookupHttp Http() => new(null, Resolve, Connect);
    }

    private static EInvoiceTaxLookupHttpRequest Get(string url) => new(EInvoiceTaxLookupMethod.Get, url, null, [], 5);

    [Fact]
    public async Task Rebinding_LuotMotCongKhai_LuotHaiLoopback_BiChan_KhongNoiTuyetDoi()
    {
        var script = new Script([Public], [IPAddress.Loopback]);
        using var http = script.Http();

        var result = await http.SendAsync(Get("https://tra-cuu.vidu.vn/x/0101234567"), CancellationToken.None);

        Assert.False(result.Ok);
        Assert.Equal(EInvoiceTaxLookupRules.MsgConnect, result.Error);
        Assert.Equal(2, script.Resolves);       // lượt 1 báo sớm, lượt 2 lúc nối — mỗi lượt phân giải lại
        Assert.Empty(script.Connects);          // không một kết nối nào tới 127.0.0.1
    }

    [Fact]
    public async Task Rebinding_LuotHaiTroVeMangNoiBo_BiChan()
    {
        var script = new Script([Public], [IPAddress.Parse("10.1.2.3")]);
        using var http = script.Http();

        await http.SendAsync(Get("https://tra-cuu.vidu.vn/x/0101234567"), CancellationToken.None);

        Assert.Empty(script.Connects);
    }

    [Fact]
    public async Task MoiLuotPhanGiaiLai_KhongNhoKetQuaLuotTruoc()
    {
        var script = new Script([Public], [IPAddress.Loopback]);
        using var http = script.Http();

        var first = await http.ResolveAllowedAsync("tra-cuu.vidu.vn", CancellationToken.None);
        var second = await http.ResolveAllowedAsync("tra-cuu.vidu.vn", CancellationToken.None);

        Assert.Equal(new[] { Public }, first);
        Assert.Null(second);
    }

    [Fact]
    public async Task HaiLuotDeuCongKhai_NoiDungDiaChiDaKiem_VaDungCong443()
    {
        var script = new Script([Public]);
        using var http = script.Http();

        var result = await http.SendAsync(Get("https://tra-cuu.vidu.vn/x/0101234567"), CancellationToken.None);

        Assert.False(result.Ok);   // luồng giả không bắt tay TLS được — chỉ cần biết nối tới đâu
        var connect = Assert.Single(script.Connects);
        Assert.Equal(Public, connect.Address);
        Assert.Equal(443, connect.Port);
    }

    [Fact]
    public async Task MotTrongCacDiaChiLaNoiBo_ChanCaNhom_KhongNoiDiaChiCongKhaiConLai()
    {
        var script = new Script([Public, IPAddress.Parse("10.0.0.5")]);
        using var http = script.Http();

        var result = await http.SendAsync(Get("https://tra-cuu.vidu.vn/x/0101234567"), CancellationToken.None);

        Assert.Equal(EInvoiceTaxLookupRules.MsgBlocked, result.Error);
        Assert.Empty(script.Connects);
    }

    [Theory]
    [InlineData("::ffff:0:8.8.8.8")]         // SIIT
    [InlineData("2404:6800::5efe:8.8.8.8")]  // ISATAP
    [InlineData("64:ff9b::808:808")]         // NAT64
    [InlineData("168.63.129.16")]            // wire server Azure
    public async Task DiaChiBocIPv4HoacNenTang_BiChan(string answer)
    {
        var script = new Script([IPAddress.Parse(answer)]);
        using var http = script.Http();

        var result = await http.SendAsync(Get("https://tra-cuu.vidu.vn/x/0101234567"), CancellationToken.None);

        Assert.Equal(EInvoiceTaxLookupRules.MsgBlocked, result.Error);
        Assert.Empty(script.Connects);
    }

    [Theory]
    [InlineData("https://tra-cuu.vidu.vn:8080/x/1")]
    [InlineData("https://tra-cuu.vidu.vn:80/x/1")]
    [InlineData("https://tra-cuu.vidu.vn:6379/x/1")]
    [InlineData("https://8.8.8.8/x/1")]
    [InlineData("https://[2404:6800::1]/x/1")]
    [InlineData("https://localhost/x/1")]
    [InlineData("https://may-noi-bo/x/1")]
    [InlineData("http://tra-cuu.vidu.vn/x/1")]
    public async Task CongLaDiaChiIPTenNoiBoGiaoThucKhac_BiChanTruocKhiPhanGiai(string url)
    {
        var script = new Script([Public]);
        using var http = script.Http();

        var result = await http.SendAsync(Get(url), CancellationToken.None);

        Assert.Equal(EInvoiceTaxLookupRules.MsgBlocked, result.Error);
        Assert.Equal(0, script.Resolves);
        Assert.Empty(script.Connects);
    }

    [Fact]
    public async Task Cong8443_DuocNoi()
    {
        var script = new Script([Public]);
        using var http = script.Http();

        await http.SendAsync(Get("https://tra-cuu.vidu.vn:8443/x/1"), CancellationToken.None);

        Assert.Equal(8443, Assert.Single(script.Connects).Port);
    }

    [Theory]
    [InlineData(80)]
    [InlineData(8080)]
    [InlineData(22)]
    [InlineData(444)]
    public async Task LopGhimIP_TuChoiCongNgoaiDanhSach_DuAiGoiLop(int port)
    {
        var script = new Script([Public]);
        using var http = script.Http();

        await Assert.ThrowsAsync<HttpRequestException>(async () => await http.ConnectCheckedAsync("tra-cuu.vidu.vn", port, CancellationToken.None));

        Assert.Equal(0, script.Resolves);
        Assert.Empty(script.Connects);
    }

    [Theory]
    [InlineData(443)]
    [InlineData(8443)]
    public async Task LopGhimIP_NhanCong443Va8443_VaNoiDungDiaChiDaKiem(int port)
    {
        var script = new Script([Public]);
        using var http = script.Http();

        await using var stream = await http.ConnectCheckedAsync("tra-cuu.vidu.vn", port, CancellationToken.None);

        Assert.NotNull(stream);
        Assert.Equal((Public, port), Assert.Single(script.Connects));
    }

    [Fact]
    public async Task LopGhimIP_DiaChiIPVietThangLoopback_BiChan_KhongPhanGiai()
    {
        var script = new Script([Public]);
        using var http = script.Http();

        await Assert.ThrowsAsync<HttpRequestException>(async () => await http.ConnectCheckedAsync("127.0.0.1", 443, CancellationToken.None));

        Assert.Equal(0, script.Resolves);
        Assert.Empty(script.Connects);
    }
}
