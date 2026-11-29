using System.Security.Cryptography;
using System.Text.Json;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.DTO;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.EInvoiceProvider;

/// <summary>Khoá mã hoá của hệ thống sai hoặc thiếu lúc GHI (Sửa · Thêm đóng dòng đang mở): câu từ chối rõ, không lộ chi tiết, không ghi gì (R-09-04-37, -38).</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class EInvoiceSecretUnreadableTests : IDisposable
{
    private const string Message = "Không đọc được khoá đã lưu vì khoá mã hoá của hệ thống đã đổi hoặc thiếu; liên hệ quản trị hệ thống. Chưa có gì được ghi.";

    private readonly EInvoiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Sua_KhoaSaiHoacThieu_CauRo_KhongGhiGi(bool wrongKey)
    {
        var item = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        var edit = EInvoiceRig.EditOf(item, "r2");
        edit.TemplateNo = "2";
        var before = Snapshot(item.Id);
        BreakKey(wrongKey);

        var request = _rig.Request();
        var response = await request.Service.Edit(edit);

        AssertUnreadable(response, request);
        Snapshot(item.Id).Should().Equal(before);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ThemDongDongMo_KhoaSaiHoacThieu_CauRo_KhongGhiGi(bool wrongKey)
    {
        var item = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        var before = Snapshot(item.Id);
        BreakKey(wrongKey);

        var request = _rig.Request();
        var response = await request.Service.CreateEInvoiceProvider(EInvoiceRig.Create("r2", new DateTime(2026, 2, 1), item.Id));

        AssertUnreadable(response, request);
        Snapshot(item.Id).Should().Equal(before);
    }

    [Fact]
    public async Task SuaDongChiCoKhoaRieng_KhoaSai_CungCauRo()
    {
        var item = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        _rig.Base.Execute($"UPDATE \"EInvoiceProviderConfig\" SET ApiSecretEnc = NULL WHERE Id = {item.Id}");
        var detail = await _rig.DetailAsync(item.Id);
        EInvoiceRig.UseOtherKey();
        var request = _rig.Request();

        var edit = EInvoiceRig.EditOf(detail, "r2");
        edit.ApiSecret = "moi";
        var response = await request.Service.Edit(edit);

        AssertUnreadable(response, request);
    }

    [Fact]
    public void NhanDienLoiKhoa_KeCaBiBoc_KhongNhanNhamLoiKhac()
    {
        EInvoiceSecretUnreadableException.IsCausedByKey(new CryptographicException("x")).Should().BeTrue();
        EInvoiceSecretUnreadableException.IsCausedByKey(new InvalidOperationException("bọc", new DbUpdateException("giữa", new CryptographicException("x")))).Should().BeTrue();
        EInvoiceSecretUnreadableException.IsCausedByKey(new InvalidOperationException("lỗi khác")).Should().BeFalse("bộ mã hoá đang có khoá");
        EInvoiceSecretUnreadableException.IsCausedByKey(new DbUpdateException("lỗi ghi")).Should().BeFalse();
        EInvoiceRig.UseKey(null);
        EInvoiceSecretUnreadableException.IsCausedByKey(new InvalidOperationException("chưa có khoá chủ")).Should().BeTrue();
        EInvoiceSecretUnreadableException.IsCausedByKey(new DbUpdateException("lỗi ghi")).Should().BeFalse();
    }

    [Fact]
    public async Task LuotNap_LoiKhacDiTiepNguyenVen()
    {
        var other = new InvalidOperationException("lỗi khác");

        var act = () => EInvoiceSecretUnreadableException.GuardAsync<int>(() => Task.FromException<int>(other));
        var wrapped = () => EInvoiceSecretUnreadableException.GuardAsync<int>(() => Task.FromException<int>(new CryptographicException("x")));

        (await act.Should().ThrowAsync<InvalidOperationException>()).Which.Should().BeSameAs(other);
        (await wrapped.Should().ThrowAsync<EInvoiceSecretUnreadableException>()).Which.InnerException.Should().BeOfType<CryptographicException>();
    }

    private static void BreakKey(bool wrongKey)
    {
        if (wrongKey)
            EInvoiceRig.UseOtherKey();
        else
            EInvoiceRig.UseKey(null);
    }

    private static void AssertUnreadable(APIResponse<EInvoiceProviderSaveResultDTO> response, EInvoiceProviderRequest request)
    {
        response.Status.Should().BeFalse();
        response.Message.Should().Be(Message);
        response.Data.ResultCode.Should().Be("SECRET_UNREADABLE");
        response.Data.Item.Should().BeNull();
        var wire = JsonSerializer.Serialize(response);
        wire.Should().NotContain("SECRET-").And.NotContain("Cryptographic").And.NotContain("InvalidOperation");
        request.Log.Entries.Should().NotBeEmpty();
        request.Log.Entries.Select(x => x.Message + x.Exception).Should().NotContain(x => x.Contains("SECRET-"));
    }

    private List<string> Snapshot(int configId)
    {
        List<string> state =
        [
            .. _rig.Base.Rows("SELECT Id, TemplateNo, COALESCE(EffectiveTo, ''), COALESCE(UpdatedDate, ''), hex(ApiSecretEnc) FROM \"EInvoiceProviderConfig\" ORDER BY Id"),
            .. _rig.Base.Rows($"SELECT KeyName, hex(ValueEnc), COALESCE(UpdatedDate, '') FROM \"EInvoiceProviderConfigValue\" WHERE ProviderConfigId = {configId} ORDER BY KeyName"),
            $"values={_rig.Rows("EInvoiceProviderConfigValue")}",
            $"requests={_rig.Rows("CommandRequest")}",
            .. _rig.LogLines(),
        ];
        return state;
    }
}
