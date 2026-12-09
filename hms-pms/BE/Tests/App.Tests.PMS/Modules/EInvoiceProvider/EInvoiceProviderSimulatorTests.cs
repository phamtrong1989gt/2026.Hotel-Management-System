using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.EInvoiceProvider;

/// <summary>
/// Bộ chuyển đổi GIẢ LẬP <c>SIMULATOR</c> (#34 DEV CHỐT 2 của A-144; EInvoiceProvider decisions #29–#33): chỉ đi với cấu hình nhãn Thử — Thêm / Sửa sang Thật bị từ chối
/// <c>SIMULATOR_REAL_ENVIRONMENT</c> gắn field <c>EnvironmentLabel</c>, không ghi gì; danh sách bộ chuyển đổi trả bộ thật rồi giả lập đứng cuối; Sửa mốc lệch mà <c>RequestId</c> đã được ghi
/// bởi lần gửi trước thì phát lại kết quả cũ (không ERR-STATE), mã mới thì ERR-STATE.
/// </summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class EInvoiceProviderSimulatorTests : IDisposable
{
    private readonly EInvoiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    /// <summary>Lệnh thêm cấu hình giả lập: không tên đăng nhập, không khoá bí mật, không khoá riêng (bộ giả lập không đòi).</summary>
    private static CreateEInvoiceProviderCommand Simulator(string requestId, EInvoiceEnvironment environment)
    {
        var command = EInvoiceRig.Create(requestId);
        command.ProviderCode = EInvoiceProviderAdapters.Simulator;
        command.ApiUsername = null;
        command.ApiSecret = null;
        command.Keys = [];
        command.EnvironmentLabel = environment;
        return command;
    }

    private static T Run<T>(Task<APIResponse<T>> command) where T : class
    {
        var response = command.GetAwaiter().GetResult();
        response.Status.Should().BeTrue(response.Message);
        return response.Data;
    }

    private static void AssertSimulatorOnReal<T>(APIResponse<T> response) where T : class
    {
        response.Status.Should().BeFalse();
        response.Message.Should().Be(EInvoiceRules.MsgSimulatorRealEnvironment);
        response.Field.Should().Be("EnvironmentLabel");
    }

    [Fact]
    public async Task ThemGiaLap_MoiTruongThat_TuChoi_SimulatorRealEnvironment_KhongGhiDongNao()
    {
        var response = await _rig.Request().Service.CreateEInvoiceProvider(Simulator("r1", EInvoiceEnvironment.That));

        AssertSimulatorOnReal(response);
        response.Data.ResultCode.Should().Be("SIMULATOR_REAL_ENVIRONMENT");
        _rig.Rows("EInvoiceProviderConfig").Should().Be(0);
        _rig.Rows("EInvoiceProviderConfigValue").Should().Be(0);
        _rig.Rows("CommandRequest").Should().Be(0);
        _rig.LogLines().Should().BeEmpty();
    }

    [Fact]
    public async Task ThemGiaLap_MoiTruongThu_LuuDuoc_CoBoChuyenDoi()
    {
        var item = await _rig.AddAsync(Simulator("r1", EInvoiceEnvironment.Thu));

        item.ProviderCode.Should().Be("SIMULATOR");
        item.EnvironmentLabel.Should().Be(EInvoiceEnvironment.Thu);
        item.HasAdapter.Should().BeTrue("tra theo mã SIMULATOR tìm được bộ giả lập");
        item.RequiresUsername.Should().BeFalse();
        item.RequiresSecret.Should().BeFalse();
        _rig.Rows("EInvoiceProviderConfig").Should().Be(1);
        _rig.LogLines().Should().HaveCount(1);
    }

    [Fact]
    public async Task SuaDongGiaLap_GiuMoiTruongThu_SuaOKhacDuoc()
    {
        var item = await _rig.AddAsync(Simulator("r1", EInvoiceEnvironment.Thu));
        var edit = EInvoiceRig.EditOf(item, "r2");
        edit.TemplateNo = "2";

        var response = await _rig.Request().Service.Edit(edit);

        response.Status.Should().BeTrue(response.Message);
        (await _rig.DetailAsync(item.Id)).TemplateNo.Should().Be("2");
    }

    [Fact]
    public async Task SuaDoiSangGiaLap_KhiMoiTruongThat_TuChoi_BanGhiKhongDoi()
    {
        var command = EInvoiceRig.Create("r1");
        command.EnvironmentLabel = EInvoiceEnvironment.That;
        var item = await _rig.AddAsync(command);
        var lines = _rig.LogLines().Count;
        var edit = EInvoiceRig.EditOf(item, "r2");
        edit.ProviderCode = EInvoiceProviderAdapters.Simulator;
        edit.ApiUsername = null;

        var response = await _rig.Request().Service.Edit(edit);

        AssertSimulatorOnReal(response);
        response.Data.ResultCode.Should().Be("SIMULATOR_REAL_ENVIRONMENT");
        var now = await _rig.DetailAsync(item.Id);
        (now.ProviderCode, now.EnvironmentLabel, now.UpdatedDate).Should().Be((item.ProviderCode, (EInvoiceEnvironment?)EInvoiceEnvironment.That, item.UpdatedDate));
        _rig.Decrypted(item.Id).Keys.Should().HaveCount(2, "khoá riêng của bộ cũ không bị xoá");
        _rig.LogLines().Should().HaveCount(lines);
    }

    [Fact]
    public async Task SuaGiaLap_DoiMoiTruongSangThat_TuChoi_BanGhiKhongDoi()
    {
        var item = await _rig.AddAsync(Simulator("r1", EInvoiceEnvironment.Thu));
        var lines = _rig.LogLines().Count;
        var edit = EInvoiceRig.EditOf(item, "r2");
        edit.EnvironmentLabel = EInvoiceEnvironment.That;

        var response = await _rig.Request().Service.Edit(edit);

        AssertSimulatorOnReal(response);
        response.Data.ResultCode.Should().Be("SIMULATOR_REAL_ENVIRONMENT");
        var now = await _rig.DetailAsync(item.Id);
        (now.ProviderCode, now.EnvironmentLabel, now.UpdatedDate).Should().Be(("SIMULATOR", (EInvoiceEnvironment?)EInvoiceEnvironment.Thu, item.UpdatedDate));
        _rig.LogLines().Should().HaveCount(lines);
    }

    [Fact]
    public void DanhSachBoChuyenDoi_BoThatTruoc_GiaLapDungCuoi_TraTheoMaTimDuoc()
    {
        var adapters = _rig.Request().Service.GetAdapters();

        adapters.Status.Should().BeTrue();
        adapters.Data.Select(x => x.ProviderCode).Should().Equal("MINVOICE", "FAST", "VIETTEL", "SIMULATOR");
        var simulator = adapters.Data[^1];
        (simulator.RequiresUsername, simulator.RequiresSecret, simulator.SupportsConnectionTest).Should().Be((false, false, false));
        simulator.Keys.Should().BeEmpty();
        simulator.Capabilities.Select(x => x.Code).Should().Equal(
            "1", "2", "3a", "3b", "3c", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13", "14", "15", "16", "17", "18", "19", "20");

        EInvoiceProviderAdapters.All.Select(x => x.ProviderCode).Should().NotContain("SIMULATOR", "danh sách nhà cung cấp THẬT không đổi");
        EInvoiceProviderAdapters.Find("SIMULATOR").Should().NotBeNull();
        EInvoiceProviderAdapters.Find("simulator").Should().BeNull("so đúng chữ");
        EInvoiceProviderAdapters.IsTestOnly("SIMULATOR").Should().BeTrue();
        foreach (var code in new[] { "MINVOICE", "FAST", "VIETTEL", "simulator", "", null })
            EInvoiceProviderAdapters.IsTestOnly(code).Should().BeFalse(code ?? "null");
    }

    [Fact]
    public async Task SuaMocLech_RequestIdDaGhiBoiLanGuiTruoc_TraKetQuaCu_KhongErrState()
    {
        var item = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        EditEInvoiceProviderCommand Command()
        {
            var edit = EInvoiceRig.EditOf(item, "r2");
            edit.TemplateNo = "2";
            return edit;
        }

        // Lần gửi trước cùng RequestId thắng ngay TRƯỚC giao dịch của lần này ⇒ lần này đã qua bước tra đầu, vào giao dịch thấy mốc lệch (UpdatedDate do chính r2 đổi).
        var loser = _rig.Request(beforeTransaction: () => Run(_rig.Request().Service.Edit(Command())));

        var response = await loser.Service.Edit(Command());

        response.Status.Should().BeTrue("lần gửi cùng mã đã ghi xong");
        response.Data.IsDuplicate.Should().BeTrue();
        response.Data.ResultCode.Should().Be("ERR-DUP");
        response.Data.Item!.TemplateNo.Should().Be("2");
        _rig.Base.Rows("SELECT TemplateNo FROM \"EInvoiceProviderConfig\"").Should().Equal("2");
        _rig.LogLines().Count(x => x == "Sửa cấu hình nhà cung cấp hoá đơn điện tử").Should().Be(1, "một lần sửa, không ghi lần hai");
    }

    [Fact]
    public async Task SuaMocLech_RequestIdMoi_ErrState_KhongGhiDe()
    {
        var item = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        var winner = EInvoiceRig.EditOf(item, "r2");
        winner.TemplateNo = "2";
        var loser = _rig.Request(beforeTransaction: () => Run(_rig.Request().Service.Edit(winner)));
        var stale = EInvoiceRig.EditOf(item, "r9");
        stale.SeriesSymbol = "C26TBB";

        var response = await loser.Service.Edit(stale);

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("ERR-STATE");
        var now = await _rig.DetailAsync(item.Id);
        (now.TemplateNo, now.SeriesSymbol).Should().Be(("2", item.SeriesSymbol), "bản của lần gửi thắng giữ nguyên");
    }
}
