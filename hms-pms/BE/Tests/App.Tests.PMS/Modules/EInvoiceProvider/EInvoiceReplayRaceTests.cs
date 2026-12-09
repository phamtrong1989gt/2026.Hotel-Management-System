using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.EInvoiceProvider;

/// <summary>
/// Hai lần gửi song song cùng <c>RequestId</c>: lần thua đã qua bước tra đầu tiên, vào giao dịch thấy dữ liệu bên thắng vừa ghi và sắp bị từ chối ⇒ tra <c>RequestId</c> LẦN NỮA và trả kết quả đã lưu
/// (R-09-04-33, R-09-05-19). Mô phỏng: bên thắng chạy ngay TRƯỚC giao dịch của bên thua.
/// </summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class EInvoiceReplayRaceTests : IDisposable
{
    private readonly EInvoiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private static CreateEInvoiceTaxRateMapCommand Add(decimal rate, ETaxRateType type, string requestId) => new() { TaxRate = rate, TaxRateType = type, RequestId = requestId };

    private static EditEInvoiceTaxRateMapCommand Change(int id, ETaxRateType type, string requestId, DateTime stamp) => new() { Id = id, TaxRateType = type, RequestId = requestId, ExpectedUpdatedDate = stamp };   // mốc lúc mở hộp (A-145)

    private static T Run<T>(Task<APIResponse<T>> command) where T : class
    {
        var response = command.GetAwaiter().GetResult();
        response.Status.Should().BeTrue(response.Message);
        return response.Data;
    }

    private static void AssertReplayed(bool status, bool isDuplicate, string resultCode)
    {
        status.Should().BeTrue("lần gửi cùng mã đã ghi xong");
        isDuplicate.Should().BeTrue();
        resultCode.Should().Be("ERR-DUP");
    }

    [Fact]
    public async Task ThemCauHinh_BenThangVuaGhi_TraKetQuaCu_KhongTuChoiTrungKhoang()
    {
        var loser = _rig.Request(beforeTransaction: () => Run(_rig.Request().Service.CreateEInvoiceProvider(EInvoiceRig.Create("r1"))));

        var response = await loser.Service.CreateEInvoiceProvider(EInvoiceRig.Create("r1"));

        AssertReplayed(response.Status, response.Data.IsDuplicate, response.Data.ResultCode);
        response.Data.Item.Should().NotBeNull();
        _rig.Rows("EInvoiceProviderConfig").Should().Be(1);
    }

    [Fact]
    public async Task ThemCauHinh_NguoiKhacMaKhac_VanBiTuChoi()
    {
        var loser = _rig.Request(beforeTransaction: () => Run(_rig.Request().Service.CreateEInvoiceProvider(EInvoiceRig.Create("khac"))));

        var response = await loser.Service.CreateEInvoiceProvider(EInvoiceRig.Create("r1"));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("EFFECTIVE_RANGE_OVERLAP");
        _rig.Rows("EInvoiceProviderConfig").Should().Be(1);
    }

    [Fact]
    public async Task SuaCauHinh_BenThangVuaGhiRoiDongBiKhoa_TraKetQuaCu()
    {
        var item = await _rig.AddAsync(EInvoiceRig.Create("r1"));
        EditEInvoiceProviderCommand Command(string template, string requestId)
        {
            var edit = EInvoiceRig.EditOf(item, requestId);
            edit.TemplateNo = template;
            return edit;
        }

        var loser = _rig.Request(beforeTransaction: () =>
        {
            Run(_rig.Request().Service.Edit(Command("2", "r2")));
            // Lần sửa thứ hai mở hộp SAU lần r2 (mốc ExpectedUpdatedDate mới — A-140 C2), không dùng chi tiết cũ.
            var afterR2 = EInvoiceRig.EditOf(_rig.DetailAsync(item.Id).GetAwaiter().GetResult(), "r3");
            afterR2.TemplateNo = "3";
            Run(_rig.Request().Service.Edit(afterR2));
            _rig.SeedInvoice(1, item.Id);
        });

        var response = await loser.Service.Edit(Command("2", "r2"));

        AssertReplayed(response.Status, response.Data.IsDuplicate, response.Data.ResultCode);
        _rig.Base.Rows("SELECT TemplateNo FROM \"EInvoiceProviderConfig\"").Should().Equal("3");
    }

    [Fact]
    public async Task ThemAnhXa_BenThangVuaGhi_TraKetQuaCu_KhongBaoTrungMuc()
    {
        var loser = _rig.Request(beforeTransaction: () => Run(_rig.Request().Tax.CreateEInvoiceTaxRateMap(Add(8, ETaxRateType.Percent8, "t1"))));

        var response = await loser.Tax.CreateEInvoiceTaxRateMap(Add(8, ETaxRateType.Percent8, "t1"));

        AssertReplayed(response.Status, response.Data.IsDuplicate, response.Data.ResultCode);
        _rig.Rows("EInvoiceTaxRateMap").Should().Be(1);
    }

    [Fact]
    public async Task ThemAnhXa_NguoiKhacMaKhac_VanBaoTrungMuc()
    {
        var loser = _rig.Request(beforeTransaction: () => Run(_rig.Request().Tax.CreateEInvoiceTaxRateMap(Add(8, ETaxRateType.Percent8, "khac"))));

        var response = await loser.Tax.CreateEInvoiceTaxRateMap(Add(8, ETaxRateType.Percent8, "t1"));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("DUPLICATE_TAX_RATE");
    }

    [Fact]
    public async Task SuaAnhXa_BenThangVuaGhiRoiDongBiXoa_TraKetQuaCu_KhongBaoKhongTonTai()
    {
        var created = Run(_rig.Request().Tax.CreateEInvoiceTaxRateMap(Add(0, ETaxRateType.Percent0, "t1")));
        var (id, opened) = (created.Id!.Value, created.Item!.CreatedDate);   // cả hai lượt cùng mở hộp trên bản chưa sửa
        var loser = _rig.Request(beforeTransaction: () =>
        {
            Run(_rig.Request().Tax.Edit(Change(id, ETaxRateType.KCT_KhongChiuThue, "t2", opened)));
            Run(_rig.Request().Tax.Delete(id, "t3"));
        });

        var response = await loser.Tax.Edit(Change(id, ETaxRateType.KCT_KhongChiuThue, "t2", opened));

        AssertReplayed(response.Status, response.Data.IsDuplicate, response.Data.ResultCode);
        _rig.Rows("EInvoiceTaxRateMap").Should().Be(0);
    }

    [Fact]
    public async Task XoaAnhXa_BenThangVuaXoa_TraKetQuaCu_KhongBaoKhongTonTai()
    {
        var id = Run(_rig.Request().Tax.CreateEInvoiceTaxRateMap(Add(8, ETaxRateType.Percent8, "t1"))).Id!.Value;
        var loser = _rig.Request(beforeTransaction: () => Run(_rig.Request().Tax.Delete(id, "d1")));

        var response = await loser.Tax.Delete(id, "d1");

        AssertReplayed(response.Status, response.Data.IsDuplicate, response.Data.ResultCode);
        _rig.Rows("EInvoiceTaxRateMap").Should().Be(0);
    }
}
