using System.Data;
using System.Data.Common;
using System.Text.Json;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using Microsoft.EntityFrameworkCore;
using PTCore.Application;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.EInvoiceProvider;

/// <summary>Thêm cấu hình: ghi khoá mã hoá, đóng dòng cũ cùng giao dịch, khoảng hiệu lực không giao, hai lệnh đồng thời, <c>RequestId</c>, kiểm đầu vào (R-09-04-3…14, -33…37).</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class EInvoiceProviderCreateTests : IDisposable
{
    private readonly EInvoiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task ThemDongDau_GhiBanMa_DocLaiDuoc_KhongPhanHoiHayNhatKyNaoMangKhoa()
    {
        var response = await _rig.Request().Service.CreateEInvoiceProvider(EInvoiceRig.Create("r1"));

        response.Status.Should().BeTrue(response.Message);
        response.Data.ResultCode.Should().Be("OK");
        response.Data.ClosedConfigId.Should().BeNull();
        var item = response.Data.Item!;
        item.IsActive.Should().BeTrue();
        item.EffectiveTo.Should().BeNull();
        item.HasApiSecret.Should().BeTrue();
        item.Keys.Should().OnlyContain(x => x.IsSet);
        _rig.Base.Rows($"SELECT HotelId, CreatedUser FROM \"EInvoiceProviderConfig\"").Should().Equal($"1|{EInvoiceRig.ActorId}");
        _rig.Base.Rows($"SELECT DISTINCT HotelId, ProviderConfigId FROM \"EInvoiceProviderConfigValue\"").Should().Equal($"1|{item.Id}");

        // CSDL chỉ chứa bản mã; đọc lại qua EF ra bản rõ (R-09-04-9).
        EInvoiceRig.Text(_rig.RawSecret(item.Id)!).Should().NotContain(EInvoiceRig.Secret);
        EInvoiceRig.Text(_rig.RawValue(item.Id, "MaDvcs")!).Should().NotContain(EInvoiceRig.Dvcs);
        EInvoiceRig.Text(_rig.RawValue(item.Id, "AccountTaxCode")!).Should().NotContain(EInvoiceRig.TaxCode);
        _rig.RawSecret(item.Id)![0].Should().Be(1, "byte đầu là phiên bản của khối mã hoá");
        var (secret, keys) = _rig.Decrypted(item.Id);
        secret.Should().Be(EInvoiceRig.Secret);
        keys.Should().BeEquivalentTo(new Dictionary<string, string?> { ["MaDvcs"] = EInvoiceRig.Dvcs, ["AccountTaxCode"] = EInvoiceRig.TaxCode });

        JsonSerializer.Serialize(response).Should().NotContain("SECRET-");
        _rig.AllSideTexts().Should().NotContain("SECRET-");
        _rig.LogLines().Should().ContainSingle().Which.Should().StartWith("Thêm cấu hình nhà cung cấp MINVOICE");
        _rig.Base.Rows("SELECT ObjectId, DepartmentId FROM \"Log\"").Should().Equal($"{item.Id}|{EInvoiceRig.Dept1}");
        _rig.Rows("CommandRequest").Should().Be(1);
    }

    [Fact]
    public async Task KhoaVaoCoKhoangTrang_CatTruocKhiLuu()
    {
        var command = EInvoiceRig.Create("r1");
        command.ApiSecret = "  " + EInvoiceRig.Secret + "  ";
        command.Keys![0]!.Value = " " + EInvoiceRig.Dvcs + " ";

        var item = await _rig.AddAsync(command);

        _rig.Decrypted(item.Id).Secret.Should().Be(EInvoiceRig.Secret);
        _rig.Decrypted(item.Id).Keys["MaDvcs"].Should().Be(EInvoiceRig.Dvcs);
    }

    [Fact]
    public async Task CoDongMo_ChuaXacNhan_HoiVaKhongDoiGi_XacNhanThiDongCuVaThemMoiCungGiaoDich()
    {
        var first = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        var second = EInvoiceRig.Create("r2", new DateTime(2026, 3, 1, 8, 30, 0));

        var ask = await _rig.Request().Service.CreateEInvoiceProvider(second);

        ask.Status.Should().BeFalse();
        ask.Data.ResultCode.Should().Be("CONFIRM_CLOSE_REQUIRED");
        ask.Message.Should().Be($"Dòng cấu hình {first.Id} sẽ đóng tại 01/03/2026 08:30");
        ask.Data.ConfirmClose!.OpenConfigId.Should().Be(first.Id);
        ask.Data.ConfirmClose.Warning.Should().BeNull("cùng nhà cung cấp");
        _rig.Rows("EInvoiceProviderConfig").Should().Be(1);
        _rig.Rows("CommandRequest").Should().Be(1, "yêu cầu xác nhận không lưu theo RequestId");

        second.ConfirmCloseConfigId = first.Id;
        var request = _rig.Request();
        var done = await request.Service.CreateEInvoiceProvider(second);

        done.Status.Should().BeTrue(done.Message);
        done.Data.ClosedConfigId.Should().Be(first.Id);
        request.Transaction.Levels.Should().Equal(IsolationLevel.Serializable);
        var old = await _rig.DetailAsync(first.Id);
        old.EffectiveTo.Should().Be(new DateTime(2026, 3, 1, 8, 30, 0));
        old.IsActive.Should().BeTrue();
        _rig.Base.Rows($"SELECT UpdatedUser FROM \"EInvoiceProviderConfig\" WHERE Id = {first.Id}").Should().Equal($"{EInvoiceRig.ActorId}");
        _rig.Decrypted(first.Id).Secret.Should().Be(EInvoiceRig.Secret, "đóng dòng không đụng khoá cũ");
        _rig.LogLines().Should().HaveCount(3);
        _rig.LogLines()[1].Should().Be($"Đóng cấu hình, thay bằng cấu hình {done.Data.ConfigId}. Hiệu lực đến: (trống) → 01/03/2026 08:30");
    }

    [Theory]
    [InlineData("2026-01-01T00:00:00")]
    [InlineData("2025-06-01T00:00:00")]
    public async Task HieuLucTuKhongLonHonDongMo_TrungKhoang(string from)
    {
        var first = await _rig.AddAsync(EInvoiceRig.Create("r1"));

        var response = await _rig.Request().Service.CreateEInvoiceProvider(EInvoiceRig.Create("r2", DateTime.Parse(from), first.Id));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("EFFECTIVE_RANGE_OVERLAP");
        response.Message.Should().Be($"Khoảng hiệu lực trùng với cấu hình {first.Id}");
        _rig.Rows("EInvoiceProviderConfig").Should().Be(1);
    }

    [Fact]
    public async Task GiaoDongDaDongNhungConHieuLuc_TrungKhoang_DongDaTatKhongTinh()
    {
        var first = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        var close = EInvoiceRig.EditOf(first, "r2");
        close.EffectiveTo = new DateTime(2026, 6, 1);
        (await _rig.Request().Service.Edit(close)).Status.Should().BeTrue();

        var inside = await _rig.Request().Service.CreateEInvoiceProvider(EInvoiceRig.Create("r3", new DateTime(2026, 5, 1)));
        inside.Data.ResultCode.Should().Be("EFFECTIVE_RANGE_OVERLAP");

        var off = EInvoiceRig.EditOf(await _rig.DetailAsync(first.Id), "r4");
        off.IsActive = false;
        (await _rig.Request().Service.Edit(off)).Status.Should().BeTrue();
        (await _rig.Request().Service.CreateEInvoiceProvider(EInvoiceRig.Create("r5", new DateTime(2026, 5, 1)))).Status.Should().BeTrue("dòng tắt không tham gia kiểm giao nhau");
    }

    [Fact]
    public async Task ChamMep_HieuLucTuBangHieuLucDenCuaDongDaDong_Duoc()
    {
        var first = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        var close = EInvoiceRig.EditOf(first, "r2");
        close.EffectiveTo = new DateTime(2026, 6, 1);
        (await _rig.Request().Service.Edit(close)).Status.Should().BeTrue();

        (await _rig.Request().Service.CreateEInvoiceProvider(EInvoiceRig.Create("r3", new DateTime(2026, 6, 1)))).Status.Should().BeTrue();
    }

    [Fact]
    public async Task DoiNhaCungCap_ConHoaDonDaKyChuaPhatHanh_CanhBaoToiDa20_CungNhaCungCapKhongCanhBao()
    {
        var first = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        var ids = Enumerable.Range(0, 22).Select(_ => _rig.SeedInvoice(1, first.Id)).ToList();
        _rig.SeedInvoice(1, first.Id, status: 2, number: "0000001");   // đã phát hành
        _rig.SeedInvoice(2, first.Id);                                  // khách sạn khác

        var other = await _rig.Request().Service.CreateEInvoiceProvider(EInvoiceRig.CreateViettel("r2", new DateTime(2026, 3, 1)));

        var confirm = other.Data.ConfirmClose!;
        confirm.UnissuedTotal.Should().Be(22);
        confirm.UnissuedInvoiceIds.Should().Equal(ids.Take(20));
        confirm.Warning.Should().StartWith($"Có 22 hoá đơn đã ký chưa phát hành: Nháp số {ids[0]}, Nháp số {ids[1]}")
            .And.Contain("sẽ vẫn phát hành qua nhà cung cấp MINVOICE").And.NotContain($"Nháp số {ids[20]},");

        var same = await _rig.Request().Service.CreateEInvoiceProvider(EInvoiceRig.Create("r3", new DateTime(2026, 3, 1)));
        same.Data.ConfirmClose!.Warning.Should().BeNull();
        same.Data.ConfirmClose.UnissuedTotal.Should().Be(0);

        var viettel = EInvoiceRig.CreateViettel("r2", new DateTime(2026, 3, 1));
        viettel.ConfirmCloseConfigId = first.Id;
        (await _rig.Request().Service.CreateEInvoiceProvider(viettel)).Status.Should().BeTrue("cảnh báo không chặn lưu");
    }

    [Fact]
    public async Task GuiLaiCungRequestId_TraKetQuaCu_KhongGhiLanHai()
    {
        var first = await _rig.Request().Service.CreateEInvoiceProvider(EInvoiceRig.Create("r1"));

        var again = await _rig.Request().Service.CreateEInvoiceProvider(EInvoiceRig.Create("r1", new DateTime(2030, 1, 1)));

        again.Status.Should().BeTrue();
        again.Data.IsDuplicate.Should().BeTrue();
        again.Data.ResultCode.Should().Be("ERR-DUP");
        again.Message.Should().Be("Lệnh này đã được xử lý ở lần gửi trước, kết quả lần đó được giữ nguyên.");
        again.Data.Item!.Id.Should().Be(first.Data.ConfigId);
        _rig.Rows("EInvoiceProviderConfig").Should().Be(1);
        _rig.LogLines().Should().HaveCount(1);
    }

    [Fact]
    public async Task HaiLenhDongThoi_DongMoDoiGiuaChung_ErrState_KhongHaiDongGiao()
    {
        var first = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        // Bên thắng commit NGAY trước giao dịch của bên đang thử: dòng mở không còn là dòng đã xác nhận.
        var loser = _rig.Request(beforeTransaction: () => _rig.AddAsync(EInvoiceRig.Create("win", new DateTime(2026, 4, 1), first.Id)).GetAwaiter().GetResult());

        var response = await loser.Service.CreateEInvoiceProvider(EInvoiceRig.Create("lose", new DateTime(2026, 5, 1), first.Id));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("ERR-STATE");
        response.Message.Should().Be(EInvoiceProviderRules.MsgStale);
        _rig.Rows("EInvoiceProviderConfig").Should().Be(2);
        _rig.Base.Count("SELECT COUNT(*) FROM \"EInvoiceProviderConfig\" WHERE IsActive = 1 AND EffectiveTo IS NULL").Should().Be(1);
        var replay = await _rig.Request().Service.CreateEInvoiceProvider(EInvoiceRig.Create("lose", new DateTime(2026, 5, 1), first.Id));
        replay.Data.ResultCode.Should().Be("ERR-STATE");
        replay.Message.Should().Be(EInvoiceProviderRules.MsgStale);
    }

    [Fact]
    public async Task HaiLenhDongThoi_ChuaCoDongNao_BenSauPhaiXacNhanHoacBiChan_KhongTaoDongMoThuHai()
    {
        var loser = _rig.Request(beforeTransaction: () => _rig.AddAsync(EInvoiceRig.Create("win", new DateTime(2026, 4, 1))).GetAwaiter().GetResult());

        var response = await loser.Service.CreateEInvoiceProvider(EInvoiceRig.Create("lose", new DateTime(2026, 5, 1)));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("CONFIRM_CLOSE_REQUIRED");
        _rig.Rows("EInvoiceProviderConfig").Should().Be(1);
    }

    [Fact]
    public async Task Deadlock_HoanTacCaDongCu_ErrBusy_KhongLuuRequestId()
    {
        var first = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        var request = _rig.Request(wrap: inner => new ThrowAfterActionExecutor(inner, new InvalidOperationException("transient", new DbUpdateException("x", new DeadlockError()))));

        var response = await request.Service.CreateEInvoiceProvider(EInvoiceRig.Create("r2", new DateTime(2026, 3, 1), first.Id));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("ERR-BUSY");
        _rig.Rows("EInvoiceProviderConfig").Should().Be(1);
        _rig.Rows("EInvoiceProviderConfigValue").Should().Be(2);
        (await _rig.DetailAsync(first.Id)).EffectiveTo.Should().BeNull("đóng dòng cũ và thêm dòng mới cùng một giao dịch");
        _rig.Rows("CommandRequest").Should().Be(1);
        _rig.LogLines().Should().HaveCount(1);
    }

    [Fact]
    public async Task NhatKyLoiGiuaChung_HoanTacTatCa()
    {
        var first = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        var request = _rig.Request(logOverride: inner => new FailingLogService(inner, failAtCall: 2));

        var response = await request.Service.CreateEInvoiceProvider(EInvoiceRig.Create("r2", new DateTime(2026, 3, 1), first.Id));

        response.Status.Should().BeFalse();
        _rig.Rows("EInvoiceProviderConfig").Should().Be(1);
        _rig.Rows("EInvoiceProviderConfigValue").Should().Be(2);
        (await _rig.DetailAsync(first.Id)).EffectiveTo.Should().BeNull();
        _rig.LogLines().Should().HaveCount(1);
        _rig.Rows("CommandRequest").Should().Be(1);
    }

    public static TheoryData<string, Action<CreateEInvoiceProviderCommand>, string, string> Invalid => new()
    {
        { "nha-cung-cap", c => c.ProviderCode = "BKAV", "PROVIDER_NOT_INSTALLED", "Nhà cung cấp BKAV chưa được cài bộ chuyển đổi" },
        { "mau-so", c => c.TemplateNo = "   ", "REQUIRED", "Mẫu số không được để trống" },
        { "ky-hieu-dai", c => c.SeriesSymbol = new string('A', 21), "LENGTH", "Ký hiệu tối đa 20 ký tự" },
        { "http", c => c.ApiEndpoint = "http://api.example.test", "ENDPOINT_NOT_HTTPS", "Địa chỉ kết nối phải bắt đầu bằng https://" },
        { "moi-truong", c => c.EnvironmentLabel = null, "REQUIRED", "Môi trường không được để trống" },
        { "hieu-luc", c => c.EffectiveFrom = null, "REQUIRED", "Hiệu lực từ không được để trống" },
        { "ten-dang-nhap", c => c.ApiUsername = " ", "MISSING_REQUIRED_KEY", "Thiếu khoá bắt buộc ApiUsername của nhà cung cấp MINVOICE" },
        { "khoa-bi-mat", c => c.ApiSecret = "", "MISSING_REQUIRED_KEY", "Thiếu khoá bắt buộc ApiSecret của nhà cung cấp MINVOICE" },
        { "khoa-rieng", c => c.Keys!.RemoveAt(0), "MISSING_REQUIRED_KEY", "Thiếu khoá bắt buộc MaDvcs của nhà cung cấp MINVOICE" },
        { "khoa-rieng-trong", c => c.Keys![1]!.Value = "  ", "MISSING_REQUIRED_KEY", "Thiếu khoá bắt buộc AccountTaxCode của nhà cung cấp MINVOICE" },
        { "khoa-la", c => c.Keys!.Add(EInvoiceRig.Key("SECRET-lac-cho", "x")), "KEY_NOT_ALLOWED", "Khoá không thuộc danh sách khoá của nhà cung cấp MINVOICE" },
        { "khoa-bo-khac", c => c.Keys!.Add(EInvoiceRig.Key("ProxyCode", "x")), "KEY_NOT_ALLOWED", "Khoá không thuộc danh sách khoá của nhà cung cấp MINVOICE" },
        { "khoa-null", c => c.Keys!.Add(null), "KEY_NOT_ALLOWED", "Khoá không thuộc danh sách khoá của nhà cung cấp MINVOICE" },
        { "khoa-trung", c => c.Keys!.Add(EInvoiceRig.Key("MaDvcs", "y")), "KEY_DUPLICATED", "Khoá MaDvcs được gửi nhiều lần" },
        { "khoa-qua-dai", c => c.ApiSecret = new string('k', 1001), "LENGTH", "Khoá bí mật tối đa 1000 ký tự" },
    };

    [Theory]
    [MemberData(nameof(Invalid))]
    public async Task TuChoi_KhongGhi_KhongLuuRequestId(string name, Action<CreateEInvoiceProviderCommand> mutate, string code, string message)
    {
        var command = EInvoiceRig.Create("r1");
        mutate(command);

        var response = await _rig.Request().Service.CreateEInvoiceProvider(command);

        response.Status.Should().BeFalse(name);
        response.Data.ResultCode.Should().Be(code);
        response.Message.Should().Be(message);
        JsonSerializer.Serialize(response).Should().NotContain("SECRET-");
        _rig.Rows("EInvoiceProviderConfig").Should().Be(0);
        _rig.Rows("EInvoiceProviderConfigValue").Should().Be(0);
        _rig.Rows("CommandRequest").Should().Be(0);
        _rig.LogLines().Should().BeEmpty();
    }

    [Fact]
    public async Task KhoaDaiNhatChoPhep_TiengVietBaByte_VanLuuDuoc()
    {
        var command = EInvoiceRig.Create("r1");
        command.ApiSecret = new string('ệ', 1000);
        command.Keys![0]!.Value = new string('ệ', 2000);

        var item = await _rig.AddAsync(command);

        _rig.Decrypted(item.Id).Secret.Should().HaveLength(1000);
        _rig.Decrypted(item.Id).Keys["MaDvcs"].Should().HaveLength(2000);
    }

    [Fact]
    public async Task KhachSanKhac_CoDongRiengKhongAnhHuong()
    {
        var mine = await _rig.AddAsync(EInvoiceRig.Create("r1"));

        var theirs = await _rig.AddAsync(EInvoiceRig.Create("r1"), EInvoiceRig.Dept2);

        theirs.Id.Should().NotBe(mine.Id);
        (await _rig.DetailAsync(mine.Id)).EffectiveTo.Should().BeNull();
        var list = await _rig.Request(EInvoiceRig.Dept2).Service.SearchPagedAsync(new EInvoiceProviderSearchPagedCommand());
        list.Data.Select(x => x.Id).Should().Equal(theirs.Id);
    }

    private sealed class DeadlockError : DbException
    {
        public int Number => 1205;
    }

    /// <summary>Chạy trọn thân giao dịch rồi ném — mô phỏng deadlock lúc commit để soi hoàn tác.</summary>
    private sealed class ThrowAfterActionExecutor(ITransactionExecutor inner, Exception error) : ITransactionExecutor
    {
        public Task ExecuteInTransactionAsync(Func<Task> action, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
            => inner.ExecuteInTransactionAsync(async () => { await action(); throw error; }, isolationLevel, cancellationToken);

        public Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> func, IsolationLevel isolationLevel = IsolationLevel.RepeatableRead, CancellationToken cancellationToken = default)
            => inner.ExecuteInTransactionAsync<T>(async () => { await func(); throw error; }, isolationLevel, cancellationToken);
    }

    private sealed class FailingLogService(ILogService inner, int failAtCall) : ILogService
    {
        private int _calls;

        public Task AddLogAsync(long objectId, string action, LogType type = LogType.Other, bool isSuccess = true)
            => Next(() => inner.AddLogAsync(objectId, action, type, isSuccess));

        public Task AddLogAsync(string objectName, long objectId, string action, LogType type = LogType.Other, bool isSuccess = true)
            => Next(() => inner.AddLogAsync(objectName, objectId, action, type, isSuccess));

        public Task AddLogAsync(string objectName, string objectId, string action, LogType type = LogType.Other, bool isSuccess = true)
            => Next(() => inner.AddLogAsync(objectName, objectId, action, type, isSuccess));

        public Task AddLogsAsync(IReadOnlyCollection<LogLine> lines) => Next(() => inner.AddLogsAsync(lines));

        private Task Next(Func<Task> run) => ++_calls == failAtCall ? throw new InvalidOperationException("log down") : run();
    }
}
