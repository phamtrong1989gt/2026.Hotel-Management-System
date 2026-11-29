using System.Text.Json;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.Modules.EInvoiceProvider;

/// <summary>Sửa cấu hình: giữ / thay / xoá khoá, ô khoá khi đã dùng, đổi nhà cung cấp, xác nhận xoá khoá, bộ bị gỡ, khoảng hiệu lực, ERR-STATE, khách sạn chéo (R-09-04-9…23).</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class EInvoiceProviderEditTests : IDisposable
{
    private readonly EInvoiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task KhoaDeTrong_GiuNguyenBanMa_NhatKyKhongNhacKhoa()
    {
        var item = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        var secretBefore = _rig.RawSecret(item.Id);
        var valueBefore = _rig.RawValue(item.Id, "MaDvcs");
        var command = EInvoiceRig.EditOf(item, "r2");
        command.TemplateNo = "2";
        command.Keys = [EInvoiceRig.Key("MaDvcs", null), EInvoiceRig.Key("AccountTaxCode", "   ")];

        var request = _rig.Request();
        var response = await request.Service.Edit(command);

        response.Status.Should().BeTrue(response.Message);
        request.Transaction.Levels.Should().Equal([System.Data.IsolationLevel.Serializable], "khoảng hiệu lực không có chỉ mục duy nhất nên Sửa cũng Serializable");
        _rig.RawSecret(item.Id).Should().Equal(secretBefore, "giữ khoá thì EF không ghi lại cột");
        _rig.RawValue(item.Id, "MaDvcs").Should().Equal(valueBefore);
        _rig.Decrypted(item.Id).Keys["AccountTaxCode"].Should().Be(EInvoiceRig.TaxCode);
        _rig.LogLines().Skip(1).Should().Equal(EInvoiceProviderChangeLog.EditOperation, "Mẫu số: '1' → '2'");
    }

    [Fact]
    public async Task ThayKhoa_BanMaMoi_NhatKyChiDaDoi_KhongGiaTri()
    {
        var item = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        var command = EInvoiceRig.EditOf(item, "r2");
        command.ApiSecret = "SECRET-new-api";
        command.Keys = [EInvoiceRig.Key("MaDvcs", "SECRET-new-dvcs")];
        command.ApiUsername = "user2";

        var response = await _rig.Request().Service.Edit(command);

        response.Status.Should().BeTrue(response.Message);
        _rig.Decrypted(item.Id).Secret.Should().Be("SECRET-new-api");
        _rig.Decrypted(item.Id).Keys["MaDvcs"].Should().Be("SECRET-new-dvcs");
        _rig.Decrypted(item.Id).Keys["AccountTaxCode"].Should().Be(EInvoiceRig.TaxCode);
        EInvoiceRig.Text(_rig.RawSecret(item.Id)!).Should().NotContain("SECRET-new-api");
        _rig.LogLines().Skip(1).Should().Equal(EInvoiceProviderChangeLog.EditOperation, "Tên đăng nhập: 'user1' → 'user2'", "ApiSecret: đã đổi", "Khoá MaDvcs: đã đổi");
        _rig.AllSideTexts().Should().NotContain("SECRET-");
        JsonSerializer.Serialize(response).Should().NotContain("SECRET-");
    }

    [Theory]
    [InlineData("ApiSecret")]
    [InlineData("MaDvcs")]
    public async Task XoaKhoaBatBuoc_TuChoi_KhongLuuCaOKhacDaSua(string field)
    {
        var item = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        var command = EInvoiceRig.EditOf(item, "r2");
        command.TemplateNo = "9";
        if (field == "ApiSecret") command.ApiSecret = "";
        else command.Keys = [EInvoiceRig.Key(field, "")];

        var response = await _rig.Request().Service.Edit(command);

        response.Data.ResultCode.Should().Be("MISSING_REQUIRED_KEY");
        response.Field.Should().Be(field);
        (await _rig.DetailAsync(item.Id)).TemplateNo.Should().Be("1");
        _rig.Decrypted(item.Id).Secret.Should().Be(EInvoiceRig.Secret);
        _rig.LogLines().Should().HaveCount(1);
    }

    [Fact]
    public async Task XoaKhoaKhongBatBuoc_DongChuaDung_XoaNgay_GiuDong()
    {
        var item = await _rig.AddAsync(EInvoiceRig.CreateViettel("r1"));
        item.Keys.Single(x => x.KeyName == "InvoiceTypeCode").CanClear.Should().BeTrue();
        var command = EInvoiceRig.EditOf(item, "r2");
        command.Keys = [EInvoiceRig.Key("InvoiceTypeCode", "")];

        var response = await _rig.Request().Service.Edit(command);

        response.Status.Should().BeTrue(response.Message);
        _rig.Rows("EInvoiceProviderConfigValue").Should().Be(2, "xoá giá trị giữ dòng");
        _rig.RawValue(item.Id, "InvoiceTypeCode").Should().BeNull();
        response.Data.Item!.Keys.Single(x => x.KeyName == "InvoiceTypeCode").IsSet.Should().BeFalse();
        _rig.LogLines().Last().Should().Be("Khoá InvoiceTypeCode: đã đổi");
    }

    [Fact]
    public async Task XoaKhoa_DongDaDung_PhaiXacNhan()
    {
        var item = await _rig.AddAsync(EInvoiceRig.CreateViettel("r1"));
        _rig.SeedInvoice(1, item.Id, status: 2, number: "1");
        _rig.SeedInvoice(1, item.Id);
        var command = EInvoiceRig.EditOf(await _rig.DetailAsync(item.Id), "r2");
        command.Keys = [EInvoiceRig.Key("InvoiceTypeCode", "")];

        var ask = await _rig.Request().Service.Edit(command);

        ask.Status.Should().BeFalse();
        ask.Data.ResultCode.Should().Be("REMOVE_VALUE_CONFIRM_REQUIRED");
        ask.Data.ConfirmRemove!.UsedCount.Should().Be(2);
        ask.Message.Should().Be("Xoá giá trị InvoiceTypeCode của cấu hình đã có 2 hoá đơn dùng? Hoá đơn đã ký không đổi, nhưng phát hành, tra cứu hoặc huỷ tiếp qua cấu hình này có thể không chạy được.");
        _rig.RawValue(item.Id, "InvoiceTypeCode").Should().NotBeNull();
        _rig.Rows("CommandRequest").Should().Be(1);

        command.ConfirmRemoveValues = true;
        (await _rig.Request().Service.Edit(command)).Status.Should().BeTrue();
        _rig.RawValue(item.Id, "InvoiceTypeCode").Should().BeNull();
    }

    [Fact]
    public async Task DongDaDung_ChiTietBaoOKhoa()
    {
        var item = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        item.LockedFields.Should().BeEmpty();
        _rig.SeedInvoice(1, item.Id);

        var detail = await _rig.DetailAsync(item.Id);

        detail.UsedCount.Should().Be(1);
        detail.LockedFields.Should().Equal("ProviderCode", "TemplateNo", "SeriesSymbol", "EffectiveFrom", "AccountTaxCode");
        detail.Keys.Single(x => x.KeyName == "AccountTaxCode").IsLocked.Should().BeTrue();
        detail.Keys.Single(x => x.KeyName == "MaDvcs").IsLocked.Should().BeFalse();
    }

    public static TheoryData<string, Action<EditEInvoiceProviderCommand>> LockedChanges => new()
    {
        { "ProviderCode", c => { c.ProviderCode = "VIETTEL"; c.ApiSecret = "x"; c.Keys = [EInvoiceRig.Key("AccountTaxCode", null)]; } },
        { "TemplateNo", c => c.TemplateNo = "2" },
        { "SeriesSymbol", c => c.SeriesSymbol = "C26TBB" },
        { "EffectiveFrom", c => c.EffectiveFrom = new DateTime(2026, 1, 2) },
        { "AccountTaxCode", c => c.Keys = [EInvoiceRig.Key("AccountTaxCode", "SECRET-other")] },
        { "AccountTaxCode", c => c.Keys = [EInvoiceRig.Key("AccountTaxCode", "")] },
        { "AccountTaxCode", c => c.Keys = [EInvoiceRig.Key("AccountTaxCode", EInvoiceRig.TaxCode)] },
    };

    [Theory]
    [MemberData(nameof(LockedChanges))]
    public async Task SuaOKhoaCuaDongDaDung_TuChoi(string field, Action<EditEInvoiceProviderCommand> mutate)
    {
        var item = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        _rig.SeedInvoice(1, item.Id);
        var command = EInvoiceRig.EditOf(await _rig.DetailAsync(item.Id), "r2");
        mutate(command);

        var response = await _rig.Request().Service.Edit(command);

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("FIELD_LOCKED");
        response.Field.Should().Be(field);
        _rig.Decrypted(item.Id).Keys["AccountTaxCode"].Should().Be(EInvoiceRig.TaxCode);
        _rig.LogLines().Should().HaveCount(1);
        _rig.Rows("CommandRequest").Should().Be(1);
    }

    [Fact]
    public async Task DongDaDung_VanSuaDuocOMo()
    {
        var item = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        _rig.SeedInvoice(1, item.Id);
        var command = EInvoiceRig.EditOf(await _rig.DetailAsync(item.Id), "r2");
        command.ApiEndpoint = "https://new.example.test";
        command.ApiUsername = "user2";
        command.ApiSecret = "SECRET-rotated";
        command.Keys = [EInvoiceRig.Key("MaDvcs", "SECRET-dvcs2"), EInvoiceRig.Key("AccountTaxCode", null)];
        command.EnvironmentLabel = EInvoiceEnvironment.That;
        command.IsActive = false;
        command.EffectiveTo = new DateTime(2026, 12, 1);

        var response = await _rig.Request().Service.Edit(command);

        response.Status.Should().BeTrue(response.Message);
        response.Data.Item!.EnvironmentLabel.Should().Be(EInvoiceEnvironment.That);
        response.Data.Item.IsActive.Should().BeFalse();
        _rig.Base.Count("SELECT COUNT(*) FROM \"EInvoice\" WHERE ProviderCode IS NULL OR ProviderCode = ''").Should().Be(1, "sửa cấu hình không đụng hoá đơn (R-09-04-18)");
        _rig.LogLines().Should().Contain(["Môi trường: Thử → Thật", "Hoạt động: Đang hoạt động → Đã tắt", "Hiệu lực đến: (trống) → 01/12/2026 00:00:00", "ApiSecret: đã đổi", "Khoá MaDvcs: đã đổi"]);
    }

    [Fact]
    public async Task DoiNhaCungCap_DongChuaDung_PhaiNhapLaiKhoa_KhoaCuBiXoa()
    {
        var item = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        var command = EInvoiceRig.EditOf(item, "r2");
        command.ProviderCode = "VIETTEL";

        var missingSecret = await _rig.Request().Service.Edit(command);
        missingSecret.Data.ResultCode.Should().Be("MISSING_REQUIRED_KEY");
        missingSecret.Message.Should().Be("Thiếu khoá bắt buộc ApiSecret của nhà cung cấp VIETTEL", "khoá bí mật cũ không còn tính khi đổi nhà cung cấp");

        command.ApiSecret = "SECRET-viettel";
        var missingTax = await _rig.Request().Service.Edit(command);
        missingTax.Message.Should().Be("Thiếu khoá bắt buộc AccountTaxCode của nhà cung cấp VIETTEL", "khoá cùng tên của bộ cũ cũng phải nhập lại");

        command.Keys = [EInvoiceRig.Key("AccountTaxCode", "SECRET-tax-new")];
        var done = await _rig.Request().Service.Edit(command);

        done.Status.Should().BeTrue(done.Message);
        var (secret, keys) = _rig.Decrypted(item.Id);
        secret.Should().Be("SECRET-viettel");
        keys["AccountTaxCode"].Should().Be("SECRET-tax-new");
        keys["MaDvcs"].Should().BeNull("khoá không còn trong bộ mới bị xoá giá trị");
        done.Data.Item!.Keys.Select(x => x.KeyName).Should().Equal("AccountTaxCode", "InvoiceTypeCode");
        _rig.LogLines().Should().Contain(["Nhà cung cấp: MINVOICE → VIETTEL", "ApiSecret: đã đổi", "Khoá AccountTaxCode: đã đổi", "Khoá MaDvcs: đã đổi"]);
        _rig.AllSideTexts().Should().NotContain("SECRET-");
    }

    [Fact]
    public async Task BoChuyenDoiBiGo_SuaOKhacDuoc_ThemKhoaBiTuChoi()
    {
        var item = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        _rig.Base.Execute($"UPDATE \"EInvoiceProviderConfig\" SET ProviderCode = 'OLDCODE' WHERE Id = {item.Id}");
        var detail = await _rig.DetailAsync(item.Id);
        detail.HasAdapter.Should().BeFalse();
        detail.Keys.Should().BeEmpty();

        var withKey = EInvoiceRig.EditOf(detail, "r2");
        withKey.Keys = [EInvoiceRig.Key("MaDvcs", "x")];
        (await _rig.Request().Service.Edit(withKey)).Data.ResultCode.Should().Be("KEY_NOT_ALLOWED");

        var ok = EInvoiceRig.EditOf(detail, "r3");
        ok.TemplateNo = "3";
        (await _rig.Request().Service.Edit(ok)).Status.Should().BeTrue();
        _rig.Decrypted(item.Id).Keys["MaDvcs"].Should().Be(EInvoiceRig.Dvcs);

        var toRemoved = EInvoiceRig.EditOf(await _rig.DetailAsync(item.Id), "r4");
        toRemoved.ProviderCode = "OTHER";
        (await _rig.Request().Service.Edit(toRemoved)).Data.ResultCode.Should().Be("PROVIDER_NOT_INSTALLED");
    }

    [Fact]
    public async Task HieuLuc_DenKhongSauTu_VaMoLaiDongGiaoNhau_TuChoi_TatDongVanLuu()
    {
        var first = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        await _rig.AddAsync(EInvoiceRig.Create("r2", new DateTime(2026, 3, 1), first.Id));
        var closed = await _rig.DetailAsync(first.Id);

        var bad = EInvoiceRig.EditOf(closed, "r3");
        bad.EffectiveTo = closed.EffectiveFrom;
        (await _rig.Request().Service.Edit(bad)).Data.ResultCode.Should().Be("EFFECTIVE_TO_INVALID");

        var reopen = EInvoiceRig.EditOf(closed, "r4");
        reopen.EffectiveTo = null;
        var overlap = await _rig.Request().Service.Edit(reopen);
        overlap.Data.ResultCode.Should().Be("EFFECTIVE_RANGE_OVERLAP");

        var off = EInvoiceRig.EditOf(closed, "r5");
        off.IsActive = false;
        off.EffectiveTo = null;
        (await _rig.Request().Service.Edit(off)).Status.Should().BeTrue("dòng tắt không kiểm giao nhau");

        var on = EInvoiceRig.EditOf(await _rig.DetailAsync(first.Id), "r6");
        on.IsActive = true;
        (await _rig.Request().Service.Edit(on)).Data.ResultCode.Should().Be("EFFECTIVE_RANGE_OVERLAP", "bật lại cũng kiểm");
    }

    [Fact]
    public async Task HttpMayCucBo_DoiSangThat_TuChoi()
    {
        var command = EInvoiceRig.Create("r1");
        command.ApiEndpoint = "http://localhost:8080";
        var item = await _rig.AddAsync(command);
        var edit = EInvoiceRig.EditOf(item, "r2");
        edit.EnvironmentLabel = EInvoiceEnvironment.That;

        (await _rig.Request().Service.Edit(edit)).Data.ResultCode.Should().Be("ENDPOINT_NOT_HTTPS");
    }

    [Fact]
    public async Task DongBiDongGiuaLucMoVaLuu_ErrState_LuuTheoRequestId()
    {
        var first = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        var stale = EInvoiceRig.EditOf(first, "stale");   // mở hộp khi dòng còn mở
        await _rig.AddAsync(EInvoiceRig.Create("r2", new DateTime(2026, 3, 1), first.Id));

        var response = await _rig.Request().Service.Edit(stale);

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("ERR-STATE");
        (await _rig.DetailAsync(first.Id)).EffectiveTo.Should().Be(new DateTime(2026, 3, 1), "không mở lại dòng vừa đóng");
        (await _rig.Request().Service.Edit(stale)).Data.ResultCode.Should().Be("ERR-STATE");
        _rig.Rows("CommandRequest").Should().Be(3);
    }

    [Fact]
    public async Task DongBiTatGiuaLucMoVaLuu_ErrState_KhongLangLeBatLai()
    {
        var item = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        var stale = EInvoiceRig.EditOf(item, "stale");   // mở hộp khi dòng còn bật
        var off = EInvoiceRig.EditOf(item, "r2");
        off.IsActive = false;
        (await _rig.Request().Service.Edit(off)).Status.Should().BeTrue();

        var response = await _rig.Request().Service.Edit(stale);

        response.Data.ResultCode.Should().Be("ERR-STATE");
        (await _rig.DetailAsync(item.Id)).IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task SuaThanhCong_GuiLai_ErrDup_KhongGhiThem()
    {
        var item = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        var command = EInvoiceRig.EditOf(item, "r2");
        command.TemplateNo = "2";
        (await _rig.Request().Service.Edit(command)).Status.Should().BeTrue();
        var lines = _rig.LogLines().Count;

        var again = await _rig.Request().Service.Edit(command);

        again.Data.ResultCode.Should().Be("ERR-DUP");
        _rig.LogLines().Should().HaveCount(lines);
    }

    [Fact]
    public async Task KhachSanKhac_DocVaSuaBiTuChoi403()
    {
        var item = await _rig.AddAsync(EInvoiceRig.Create("r1"));

        var read = _rig.Request(EInvoiceRig.Dept2);
        var detail = await read.Service.GetById(item.Id);
        detail.Status.Should().BeFalse();
        read.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();

        var write = _rig.Request(EInvoiceRig.Dept2);
        var command = EInvoiceRig.EditOf(item, "x");
        command.TemplateNo = "hack";
        var edit = await write.Service.Edit(command);
        edit.Status.Should().BeFalse();
        write.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();

        (await _rig.DetailAsync(item.Id)).TemplateNo.Should().Be("1");
        _rig.Rows("CommandRequest").Should().Be(1);
        var missing = await _rig.Request().Service.GetById(999999);
        missing.Message.Should().Be("Dữ liệu không tồn tại");
    }
}
