using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.EInvoiceProvider;
using App.Tests.PMS.Modules.Room;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Application;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Persistence.Base;
using PTCore.Tests.TestHelpers;
using System.Text;

namespace App.Tests.PMS.Modules.EInvoiceTaxLookup;

/// <summary>Hành vi nguồn tra cứu (#41): khoá mã hoá khi lưu và không lộ ra phản hồi / nhật ký; gọi theo thứ tự, lỗi thì sang nguồn kế.</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class EInvoiceTaxLookupServiceTests : IDisposable
{
    private const string Secret = "SECRET-lookup-key-0001";

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];
    private readonly FakeEInvoiceTaxLookupHttp _http = new();
    private readonly RoomServiceRig _base;

    public EInvoiceTaxLookupServiceTests()
    {
        EInvoiceRig.RestoreKey();
        _base = new RoomServiceRig();
    }

    private static CancellationToken Ct => CancellationToken.None;

    public void Dispose()
    {
        foreach (var item in _owned)
            item.Dispose();
        _base.Dispose();
    }

    private EInvoiceTaxLookupService Service(IEInvoiceTaxLookupHttp? http = null, TimeSpan? budget = null)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(_base.Connection).Options);
        _owned.Add(db);
        var user = new FakeCurrentUserService(RoomServiceRig.Dept1) { UserId = RoomServiceRig.ActorId };
        return new EInvoiceTaxLookupService(
            NullLogger<EInvoiceTaxLookupService>.Instance, new EInvoiceTaxLookupSourceRepository(db, _cache), http ?? _http,
            new LogService(new LogRepository(db, _cache), user), user, new TransactionExecutor(db))
        { LookupBudget = budget ?? TimeSpan.FromSeconds(EInvoiceTaxLookupRules.LookupTotalSeconds) };
    }

    private static CreateEInvoiceTaxLookupSourceCommand Source(string name, string host, int order = 1, bool active = true, string? secret = Secret) => new()
    {
        SortOrder = order, Name = name, IsActive = active, Method = EInvoiceTaxLookupMethod.Get, Url = $"https://{host}/business/{{mst}}", TimeoutSeconds = 5,
        Headers = secret is null ? [] : [new EInvoiceTaxLookupHeaderInput { Name = "x-api-key", Value = secret }],
        SuccessPath = "code", SuccessValue = "00", NamePath = "data.name", AddressPath = "data.address",
    };

    private static EInvoiceTaxLookupHttpResult Found(string name)
        => new(200, $"{{\"code\":\"00\",\"data\":{{\"name\":\"{name}\",\"address\":\"1 Đường B\"}}}}", null);

    private List<string> LogLines() => _base.Rows("SELECT Action FROM \"Log\" ORDER BY Id");

    private byte[]? RawHeaders(int id)
    {
        using var command = _base.Connection.CreateCommand();
        command.CommandText = $"SELECT HeadersEnc FROM \"EInvoiceTaxLookupSource\" WHERE Id = {id}";
        return command.ExecuteScalar() as byte[];
    }

    [Fact]
    public async Task Them_KhoaMaHoaKhiLuu_KhongVeClient_KhongVaoNhatKy()
    {
        var created = await Service().CreateAsync(Source("Nguồn A", "a.vidu.vn"), Ct);
        var detail = await Service().GetSourceAsync(created.Data.Id, Ct);
        var list = await Service().GetSourcesAsync(Ct);

        Assert.True(created.Status, created.Message);
        Assert.Equal("x-api-key", Assert.Single(detail.Data.HeaderNames).Name);
        Assert.DoesNotContain(Secret, System.Text.Json.JsonSerializer.Serialize(new { created, detail, list }));
        Assert.DoesNotContain(Secret, string.Join("\n", LogLines()));
        Assert.DoesNotContain(Secret, Encoding.UTF8.GetString(RawHeaders(created.Data.Id)!));
    }

    [Fact]
    public async Task Sua_DeTrongGiaTri_GiuKhoa_NhungDoiMayChuThiPhaiNhapLai()
    {
        var created = (await Service().CreateAsync(Source("Nguồn A", "a.vidu.vn"), Ct)).Data;
        var keep = Edit(created, "a.vidu.vn");
        var kept = await Service().EditAsync(keep, Ct);
        var move = Edit(kept.Data, "khac.vidu.vn");
        var moved = await Service().EditAsync(move, Ct);

        Assert.True(kept.Status, kept.Message);
        Assert.False(moved.Status);
        Assert.Equal(EInvoiceTaxLookupRules.FieldHeaders, moved.Field);
        _http.Replies["a.vidu.vn"] = Found("Công ty A");
        Assert.True((await Service().LookupAsync(new LookupEInvoiceTaxCodeCommand { TaxCode = "0101234567" }, Ct)).Status);
        Assert.Equal(Secret, Assert.Single(_http.Calls.Single().Headers).Value);
    }

    [Fact]
    public async Task GoiThu_DoiMayChu_KhongGuiKhoaDaLuu_VaKetQuaDuocChe()
    {
        var created = (await Service().CreateAsync(Source("Nguồn A", "a.vidu.vn"), Ct)).Data;
        _http.Replies["a.vidu.vn"] = new EInvoiceTaxLookupHttpResult(200, $"{{\"echo\":\"{Secret}\"}}", null);
        TestEInvoiceTaxLookupCommand Command(string host) => new()
        {
            Id = created.Id, Method = EInvoiceTaxLookupMethod.Get, Url = $"https://{host}/business/{{mst}}", TimeoutSeconds = 5, TaxCode = "0101234567",
            Headers = [new EInvoiceTaxLookupHeaderInput { Name = "x-api-key" }],
        };

        var other = await Service().TestAsync(Command("khac.vidu.vn"), Ct);
        var same = await Service().TestAsync(Command("a.vidu.vn"), Ct);

        Assert.False(other.Status);
        Assert.Single(_http.Calls);
        Assert.True(same.Data.Ok);
        Assert.DoesNotContain(Secret, same.Data.ResponseText);
        Assert.Equal(EInvoiceTaxLookupRules.Redacted, Assert.Single(same.Data.Paths).Value);
    }

    [Fact]
    public async Task TraCuu_TheoThuTu_NguonLoiHoacTatThiSangNguonKe()
    {
        await Service().CreateAsync(Source("Nguồn tắt", "tat.vidu.vn", 0, active: false), Ct);
        await Service().CreateAsync(Source("Nguồn hỏng", "hong.vidu.vn", 1), Ct);
        await Service().CreateAsync(Source("Nguồn tốt", "tot.vidu.vn", 2, secret: null), Ct);
        _http.Replies["tot.vidu.vn"] = Found("Công ty Tốt");

        var found = await Service().LookupAsync(new LookupEInvoiceTaxCodeCommand { TaxCode = " 0101234567 " }, Ct);
        var bad = await Service().LookupAsync(new LookupEInvoiceTaxCodeCommand { TaxCode = "abc" }, Ct);
        _http.Replies["tot.vidu.vn"] = new EInvoiceTaxLookupHttpResult(200, "{\"code\":\"51\",\"data\":null}", null);
        var none = await Service().LookupAsync(new LookupEInvoiceTaxCodeCommand { TaxCode = "0101234567" }, Ct);

        Assert.True(found.Status, found.Message);
        Assert.Equal("Công ty Tốt", found.Data.Name);
        Assert.Equal("Nguồn tốt", found.Data.SourceName);
        Assert.False(bad.Status);
        Assert.Equal(EInvoiceTaxLookupRules.MsgNotFound, none.Message);
        Assert.DoesNotContain(_http.Calls, x => x.Url.Contains("tat.vidu.vn"));
        Assert.All(_http.Calls, x => Assert.EndsWith("/business/0101234567", x.Url));
    }

    [Fact]
    public async Task Xoa_GhiNhatKy_KhongConNguon()
    {
        var created = (await Service().CreateAsync(Source("Nguồn A", "a.vidu.vn"), Ct)).Data;

        var deleted = await Service().DeleteAsync(created.Id, Ct);
        var lookup = await Service().LookupAsync(new LookupEInvoiceTaxCodeCommand { TaxCode = "0101234567" }, Ct);

        Assert.True(deleted.Status, deleted.Message);
        Assert.Equal(EInvoiceTaxLookupRules.MsgNoSource, lookup.Message);
        Assert.Contains(LogLines(), x => x.StartsWith("Xoá nguồn tra cứu", StringComparison.Ordinal));
    }

[Theory]
    [InlineData("https://a.vidu.vn/business-moi/{mst}")]          // đổi đường dẫn
    [InlineData("https://a.vidu.vn/business/{mst}?k=1")]          // thêm tham số
    [InlineData("https://a.vidu.vn:8443/business/{mst}")]         // đổi cổng
    [InlineData("https://A.VIDU.VN/business/{mst}")]              // host viết hoa
    [InlineData("https://a.vidu.vn./business/{mst}")]             // dấu chấm cuối
    [InlineData("https://khac.vidu.vn/business/{mst}")]           // đổi máy chủ
    [InlineData("http://a.vidu.vn/business/{mst}")]               // đổi giao thức
    public async Task KhoaDaLuu_DoiBatKyChoNaoCuaDiaChi_PhaiNhapLai_CaSuaVaGoiThu_KhongGuiRaNgoai(string url)
    {
        var created = (await Service().CreateAsync(Source("Nguồn A", "a.vidu.vn"), Ct)).Data;
        _http.Replies["a.vidu.vn"] = Found("Công ty A");

        var edit = await Service().EditAsync(EditUrl(created, url), Ct);
        var test = await Service().TestAsync(TestUrl(created.Id, url), Ct);

        Assert.False(edit.Status);
        Assert.False(test.Status);
        Assert.Empty(_http.Calls);                                    // khoá không bị gửi tới lời gọi mới
        if (!url.StartsWith("http:", StringComparison.Ordinal))
        {
            Assert.Equal(EInvoiceTaxLookupRules.FieldHeaders, edit.Field);
            Assert.Contains("nhập lại giá trị của khoá «x-api-key»", edit.Message);
            Assert.Contains("nhập lại giá trị của khoá «x-api-key»", test.Message);
        }
    }

    [Fact]
    public async Task KhoaDaLuu_DoiCachGoiHoacNoiDungGui_PhaiNhapLai()
    {
        var post = Source("Nguồn POST", "a.vidu.vn");
        post.Method = EInvoiceTaxLookupMethod.Post;
        post.Body = "{\"m\":\"{mst}\"}";
        var created = (await Service().CreateAsync(post, Ct)).Data;
        const string url = "https://a.vidu.vn/business/{mst}";

        var methodChanged = await Service().TestAsync(TestUrl(created.Id, url, method: EInvoiceTaxLookupMethod.Get), Ct);
        var bodyChanged = await Service().TestAsync(TestUrl(created.Id, url, method: EInvoiceTaxLookupMethod.Post, body: "{\"m\":\"{mst}\",\"x\":1}"), Ct);
        var editMethod = await Service().EditAsync(EditUrl(created, url, method: EInvoiceTaxLookupMethod.Get), Ct);
        var editBody = await Service().EditAsync(EditUrl(created, url, body: "{\"m\":\"{mst}\",\"x\":1}"), Ct);

        Assert.All(new[] { methodChanged.Message, bodyChanged.Message, editMethod.Message, editBody.Message }, m => Assert.Contains("nhập lại giá trị của khoá", m));
        Assert.Empty(_http.Calls);
    }

    [Fact]
    public async Task KhoaDaLuu_LoiGoiKhongDoi_VanDungLai_VaNhapKhoaMoiThiThayKhoaCu()
    {
        var created = (await Service().CreateAsync(Source("Nguồn A", "a.vidu.vn"), Ct)).Data;
        _http.Replies["a.vidu.vn"] = Found("Công ty A");
        const string keep = "https://a.vidu.vn/business/{mst}";

        var kept = await Service().EditAsync(EditUrl(created, keep), Ct);
        var moved = await Service().EditAsync(EditUrl(kept.Data, "https://a.vidu.vn/v2/{mst}", key: "SECRET-NEW-0002"), Ct);
        await Service().LookupAsync(new LookupEInvoiceTaxCodeCommand { TaxCode = "0101234567" }, Ct);

        Assert.True(kept.Status, kept.Message);
        Assert.True(moved.Status, moved.Message);
        Assert.Equal("SECRET-NEW-0002", Assert.Single(_http.Calls.Single().Headers).Value);
        Assert.Contains("/v2/", _http.Calls.Single().Url);
    }

    [Theory]
    [InlineData("https://127.0.0.1/x?m={mst}")]
    [InlineData("https://localhost/x?m={mst}")]
    [InlineData("https://intranet/x?m={mst}")]
    [InlineData("https://api.local/x?m={mst}")]
    [InlineData("https://2130706433/x?m={mst}")]
    [InlineData("https://[::1]/x?m={mst}")]
    public async Task LuuNguon_HostLaIPVietThangHoacTenNoiBo_BiChanNgayLucLuu(string url)
    {
        var command = Source("Nguồn X", "a.vidu.vn");
        command.Url = url;

        var created = await Service().CreateAsync(command, Ct);
        var tested = await Service().TestAsync(TestUrl(null, url, key: Secret), Ct);

        Assert.False(created.Status);
        Assert.Equal(EInvoiceTaxLookupRules.FieldUrl, created.Field);
        Assert.False(tested.Status);
        Assert.Empty(_http.Calls);
        Assert.Equal(0, _base.Count("SELECT COUNT(*) FROM \"EInvoiceTaxLookupSource\""));
    }

    [Theory]
    [InlineData("https://a.vidu.vn:8080/x?m={mst}", false)]
    [InlineData("https://a.vidu.vn:80/x?m={mst}", false)]
    [InlineData("https://a.vidu.vn:443/x?m={mst}", true)]
    [InlineData("https://a.vidu.vn:8443/x?m={mst}", true)]
    public async Task LuuNguon_ChiNhanCong443Va8443(string url, bool accepted)
    {
        var command = Source("Nguồn X", "a.vidu.vn");
        command.Url = url;

        var created = await Service().CreateAsync(command, Ct);

        Assert.Equal(accepted, created.Status);
        if (!accepted)
            Assert.Equal(EInvoiceTaxLookupRules.MsgUrlPort, created.Message);
    }

    [Fact]
    public async Task KetQuaGoiThu_KhongNhanTuMayKhach_ChiMayChuGhi_TuLanGoiThatTrenNguonDaLuu()
    {
        var created = (await Service().CreateAsync(Source("Nguồn A", "a.vidu.vn"), Ct)).Data;
        _http.Replies["a.vidu.vn"] = Found("Công ty A");

        var tested = await Service().TestAsync(TestUrl(created.Id, "https://a.vidu.vn/business/{mst}"), Ct);
        var detail = (await Service().GetSourceAsync(created.Id, Ct)).Data;

        Assert.Null(typeof(CreateEInvoiceTaxLookupSourceCommand).GetProperty("TestOk"));   // máy khách không còn chỗ gửi kết quả gọi thử
        Assert.Null(created.LastTestOk);
        Assert.True(tested.Data.Ok);
        Assert.True(tested.Data.Recorded);
        Assert.True(detail.LastTestOk);
        Assert.NotNull(detail.LastTestAt);
        Assert.Equal(created.ExpectedUpdatedDate, detail.ExpectedUpdatedDate);   // ghi kết quả không làm hộp Sửa đang mở lệch mốc
    }

    [Fact]
    public async Task KetQuaGoiThu_GoiThatBai_GhiKhongThanhCong()
    {
        var created = (await Service().CreateAsync(Source("Nguồn A", "a.vidu.vn"), Ct)).Data;
        _http.Replies["a.vidu.vn"] = new EInvoiceTaxLookupHttpResult(500, null, "Nguồn trả mã lỗi 500");

        var tested = await Service().TestAsync(TestUrl(created.Id, "https://a.vidu.vn/business/{mst}"), Ct);

        Assert.False(tested.Data.Ok);
        Assert.True(tested.Data.Recorded);
        Assert.False((await Service().GetSourceAsync(created.Id, Ct)).Data.LastTestOk);
    }

    [Fact]
    public async Task KetQuaGoiThu_CauHinhChuaLuuHoacKhoaMoi_KhongGhiVaoDanhSach()
    {
        var created = (await Service().CreateAsync(Source("Nguồn A", "a.vidu.vn"), Ct)).Data;
        _http.Replies["a.vidu.vn"] = Found("Công ty A");

        var unsaved = await Service().TestAsync(TestUrl(null, "https://a.vidu.vn/business/{mst}", key: "KHOA-CHUA-LUU-1"), Ct);
        var newKey = await Service().TestAsync(TestUrl(created.Id, "https://a.vidu.vn/business/{mst}", key: "KHOA-CHUA-LUU-2"), Ct);

        Assert.True(unsaved.Data.Ok);
        Assert.False(unsaved.Data.Recorded);
        Assert.False(newKey.Data.Recorded);                       // khoá khác bản đã lưu ⇒ chưa phải lời gọi đã lưu
        Assert.Null((await Service().GetSourceAsync(created.Id, Ct)).Data.LastTestOk);
    }

    [Fact]
    public async Task Sua_DoiLoiGoi_XoaKetQuaGoiThuCu_DoiTenThiGiu()
    {
        var created = (await Service().CreateAsync(Source("Nguồn A", "a.vidu.vn"), Ct)).Data;
        _http.Replies["a.vidu.vn"] = Found("Công ty A");
        await Service().TestAsync(TestUrl(created.Id, "https://a.vidu.vn/business/{mst}"), Ct);
        var before = (await Service().GetSourceAsync(created.Id, Ct)).Data;

        var renamed = await Service().EditAsync(Rename(EditUrl(before, "https://a.vidu.vn/business/{mst}"), "Nguồn A đổi tên"), Ct);
        var moved = await Service().EditAsync(EditUrl(renamed.Data, "https://a.vidu.vn/v2/{mst}", key: "SECRET-NEW-0002"), Ct);

        Assert.True(before.LastTestOk);
        Assert.True(renamed.Status, renamed.Message);
        Assert.True(renamed.Data.LastTestOk);                       // chỉ đổi tên: lời gọi không đổi, kết quả gọi thử còn đúng
        Assert.True(moved.Status, moved.Message);
        Assert.Null(moved.Data.LastTestOk);                         // đổi đường dẫn: kết quả cũ không còn đúng
        Assert.Null(moved.Data.LastTestAt);
    }

    [Fact]
    public async Task GoiThu_MoiLanGhiNhatKyMayChuDichVaNguoiGoi_KhongGhiKhoaHayMaSoThue()
    {
        var created = (await Service().CreateAsync(Source("Nguồn A", "a.vidu.vn"), Ct)).Data;
        _http.Replies["a.vidu.vn"] = Found("Công ty A");

        await Service().TestAsync(TestUrl(created.Id, "https://a.vidu.vn/business/{mst}"), Ct);
        await Service().TestAsync(TestUrl(null, "https://a.vidu.vn/business/{mst}", key: Secret), Ct);

        var lines = LogLines().Where(x => x.StartsWith("Gọi thử", StringComparison.Ordinal)).ToList();
        Assert.Equal(2, lines.Count);
        Assert.All(lines, x => Assert.Contains($"máy chủ a.vidu.vn, người gọi {RoomServiceRig.ActorId}", x));
        Assert.DoesNotContain(Secret, string.Join("\n", LogLines()));
        Assert.DoesNotContain("0101234567", string.Join("\n", LogLines()));
    }

    [Fact]
    public async Task ThemNguon_DemTranTrongGiaoDich_NguonThuMuoiMotBiTuChoi_KhongGhiGi()
    {
        for (var i = 0; i < EInvoiceTaxLookupRules.MaxSources; i++)
            Assert.True((await Service().CreateAsync(Source($"Nguồn {i}", $"h{i}.vidu.vn", i), Ct)).Status);

        var eleventh = await Service().CreateAsync(Source("Nguồn 11", "h11.vidu.vn", 11), Ct);

        Assert.False(eleventh.Status);
        Assert.Equal(EInvoiceTaxLookupRules.MsgTooManySources, eleventh.Message);
        Assert.Equal(EInvoiceTaxLookupRules.MaxSources, _base.Count("SELECT COUNT(*) FROM \"EInvoiceTaxLookupSource\""));
        Assert.DoesNotContain(LogLines(), x => x.Contains("Nguồn 11", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TraCuu_TranTongCaVongCacNguon_HetGioThiDungKhongThuNguonKe()
    {
        await Service().CreateAsync(Source("Nguồn 1", "h1.vidu.vn", 1), Ct);
        await Service().CreateAsync(Source("Nguồn 2", "h2.vidu.vn", 2), Ct);
        await Service().CreateAsync(Source("Nguồn 3", "h3.vidu.vn", 3), Ct);
        var hanging = new HangingHttp();
        var clock = System.Diagnostics.Stopwatch.StartNew();

        var result = await Service(hanging, TimeSpan.FromMilliseconds(300)).LookupAsync(new LookupEInvoiceTaxCodeCommand { TaxCode = "0101234567" }, Ct);

        Assert.False(result.Status);
        Assert.Equal(EInvoiceTaxLookupRules.MsgLookupTimeout, result.Message);
        Assert.Equal(1, hanging.Calls);                                   // nguồn 1 treo tới hết trần ⇒ không gọi nguồn 2, 3
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(10), $"đã chờ {clock.Elapsed}");
    }

    [Fact]
    public void TraCuu_TranMacDinhLa20Giay()
    {
        Assert.Equal(20, EInvoiceTaxLookupRules.LookupTotalSeconds);
        Assert.Equal(TimeSpan.FromSeconds(20), new EInvoiceTaxLookupService(NullLogger<EInvoiceTaxLookupService>.Instance, null!, _http, null!, null!, null!).LookupBudget);
    }

    [Fact]
    public async Task TraCuu_TenTuNguonNgoai_CatVe200KyTu_CungTranCuaONguoiMua()
    {
        await Service().CreateAsync(Source("Nguồn A", "a.vidu.vn", secret: null), Ct);
        _http.Replies["a.vidu.vn"] = Found(new string('A', 500));

        var found = await Service().LookupAsync(new LookupEInvoiceTaxCodeCommand { TaxCode = "0101234567" }, Ct);

        Assert.True(found.Status, found.Message);
        Assert.Equal(200, found.Data.Name.Length);
    }

    private static EditEInvoiceTaxLookupSourceCommand Rename(EditEInvoiceTaxLookupSourceCommand command, string name)
    {
        command.Name = name;
        return command;
    }

    private static EditEInvoiceTaxLookupSourceCommand Edit(App.Modules.PMS.Application.DTO.EInvoiceTaxLookupSourceDTO source, string host) => EditUrl(source, $"https://{host}/business/{{mst}}");

    private static EditEInvoiceTaxLookupSourceCommand EditUrl(
        App.Modules.PMS.Application.DTO.EInvoiceTaxLookupSourceDTO source, string url, string? key = null, EInvoiceTaxLookupMethod? method = null, string? body = null) => new()
    {
        Id = source.Id, ExpectedUpdatedDate = source.ExpectedUpdatedDate, SortOrder = source.SortOrder, Name = source.Name, IsActive = source.IsActive, Method = method ?? source.Method,
        Url = url, Body = body ?? source.Body, TimeoutSeconds = source.TimeoutSeconds, Headers = [new EInvoiceTaxLookupHeaderInput { Name = "x-api-key", Value = key }],
        SuccessPath = source.SuccessPath!, SuccessValue = source.SuccessValue!, NamePath = source.NamePath, AddressPath = source.AddressPath,
    };

    private static TestEInvoiceTaxLookupCommand TestUrl(int? id, string url, string? key = null, EInvoiceTaxLookupMethod method = EInvoiceTaxLookupMethod.Get, string? body = null) => new()
    {
        Id = id, Method = method, Url = url, Body = body, TimeoutSeconds = 5, TaxCode = "0101234567", Headers = [new EInvoiceTaxLookupHeaderInput { Name = "x-api-key", Value = key }],
    };

    private sealed class HangingHttp : IEInvoiceTaxLookupHttp
    {
        public int Calls { get; private set; }

        public async Task<EInvoiceTaxLookupHttpResult> SendAsync(EInvoiceTaxLookupHttpRequest request, CancellationToken ct)
        {
            Calls++;
            await Task.Delay(Timeout.Infinite, ct);
            return new EInvoiceTaxLookupHttpResult(0, null, null);
        }
    }
}
