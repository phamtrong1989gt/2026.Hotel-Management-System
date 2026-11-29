using System.Text.Json;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.EInvoiceProvider;

/// <summary>Đọc cấu hình: không khoá trong phản hồi, không giải mã khi đọc, thiếu khoá chủ không ghi bản rõ, đầu trang và danh sách (R-09-04-9, -20, -38…42).</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class EInvoiceProviderReadTests : IDisposable
{
    private readonly EInvoiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task DanhSachVaDauTrang_ThuTu_DemHoaDon_HieuLuc_CanhBaoThu()
    {
        var empty = await _rig.Request().Service.GetOverviewAsync();
        empty.Data.Should().BeEquivalentTo(new { HotelName = "Khách sạn Một", ConfigCount = 0, HasEffectiveConfig = false, IsTestEnvironment = false });

        var first = await _rig.AddAsync(EInvoiceRig.Create("r1", new DateTime(2020, 1, 1)));
        var second = await _rig.AddAsync(EInvoiceRig.Create("r2", new DateTime(2020, 6, 1), first.Id));
        var future = await _rig.AddAsync(EInvoiceRig.Create("r3", new DateTime(2099, 1, 1), second.Id));
        _rig.SeedInvoice(1, first.Id, status: 2, number: "1");
        _rig.SeedInvoice(1, first.Id);
        _rig.SeedInvoice(2, first.Id);

        var list = await _rig.Request().Service.SearchPagedAsync(new EInvoiceProviderSearchPagedCommand());

        list.Status.Should().BeTrue();
        list.Total.Should().Be(3);
        list.PageSize.Should().Be(50);
        list.Data.Select(x => x.Id).Should().Equal(future.Id, second.Id, first.Id);
        list.Data.Select(x => x.IsEffective).Should().Equal(false, true, false);
        list.Data.Select(x => x.UsedCount).Should().Equal(0, 0, 2);
        (await _rig.Request().Service.SearchPagedAsync(new EInvoiceProviderSearchPagedCommand { PageSize = 1000 })).PageSize.Should().Be(100);

        var overview = (await _rig.Request().Service.GetOverviewAsync()).Data;
        overview.Should().BeEquivalentTo(new { ConfigCount = 3, HasEffectiveConfig = true, EffectiveConfigId = (int?)second.Id, EffectiveProviderCode = "MINVOICE", IsTestEnvironment = true });

        var real = EInvoiceRig.EditOf(await _rig.DetailAsync(second.Id), "r4");
        real.EnvironmentLabel = EInvoiceEnvironment.That;
        (await _rig.Request().Service.Edit(real)).Status.Should().BeTrue();
        (await _rig.Request().Service.GetOverviewAsync()).Data.IsTestEnvironment.Should().BeFalse();
    }

    [Fact]
    public async Task PhanHoiDoc_KhongMangKhoa_VaKhongCoThuocTinhGiaTri()
    {
        var item = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        var service = _rig.Request().Service;

        var json = string.Join("\n",
            JsonSerializer.Serialize(await service.GetById(item.Id)),
            JsonSerializer.Serialize(await service.SearchPagedAsync(new EInvoiceProviderSearchPagedCommand())),
            JsonSerializer.Serialize(await service.GetOverviewAsync()),
            JsonSerializer.Serialize(service.GetAdapters()));

        json.Should().NotContain("SECRET-").And.NotContain("\"ApiSecret\":").And.NotContain("\"Value\":");
        json.Should().Contain("\"HasApiSecret\":true");
    }

    [Fact]
    public async Task SaiKhoaChu_DocVanChay_SuaLoi_KhongDoiDuLieu()
    {
        var item = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        var raw = _rig.RawSecret(item.Id);
        EInvoiceRig.UseOtherKey();

        var detail = await _rig.Request().Service.GetById(item.Id);
        var list = await _rig.Request().Service.SearchPagedAsync(new EInvoiceProviderSearchPagedCommand());

        detail.Status.Should().BeTrue("đọc chỉ lấy cờ «đã đặt», không giải mã");
        detail.Data.HasApiSecret.Should().BeTrue();
        list.Data.Should().ContainSingle();

        var edit = EInvoiceRig.EditOf(detail.Data, "r2");
        edit.TemplateNo = "2";
        var request = _rig.Request();
        var response = await request.Service.Edit(edit);

        response.Status.Should().BeFalse("ghi cần đọc khoá của dòng — sai khoá chủ thì lỗi");
        _rig.RawSecret(item.Id).Should().Equal(raw);
        _rig.Base.Rows("SELECT TemplateNo FROM \"EInvoiceProviderConfig\"").Should().Equal("1");
        JsonSerializer.Serialize(response).Should().NotContain("SECRET-");
        request.Log.Entries.Select(x => x.Message + x.Exception).Should().NotContain(x => x.Contains("SECRET-"));
    }

    [Fact]
    public async Task ThieuKhoaChu_Them_Loi_KhongBaoGioLuuBanRo()
    {
        EInvoiceRig.UseKey(null);
        var request = _rig.Request();

        var response = await request.Service.CreateEInvoiceProvider(EInvoiceRig.Create("r1"));

        response.Status.Should().BeFalse();
        _rig.Rows("EInvoiceProviderConfig").Should().Be(0);
        _rig.Rows("EInvoiceProviderConfigValue").Should().Be(0);
        _rig.Rows("CommandRequest").Should().Be(0);
        _rig.LogLines().Should().BeEmpty();
        JsonSerializer.Serialize(response).Should().NotContain("SECRET-");
        request.Log.Entries.Should().NotBeEmpty();
        request.Log.Entries.Select(x => x.Message + x.Exception).Should().NotContain(x => x.Contains("SECRET-"), "câu lỗi / ngoại lệ không chép khoá (R-09-04-38)");
    }
}
