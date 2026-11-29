using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.Product;

/// <summary>
/// Ô «Dịch vụ liên kết» TÌM PHÍA MÁY CHỦ (R-02-11-12, UI-02-11-2; dev chốt 2026-11-26): <c>SearchServices</c> giữ trần 50 mục MỖI LƯỢT, từ khoá tìm được dịch vụ ngoài trang đầu;
/// lưu sản phẩm giữ liên kết tới dịch vụ nằm ngoài trang đầu. Kèm câu từ chối ngưỡng tồn vượt trần (R-02-11-8).
/// </summary>
public sealed class ProductServiceLookupTests : IDisposable
{
    private readonly ProductServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task TimDichVu_GiuTran50MoiLuot_TuKhoaTimDuocDichVuNgoaiTrangDau_ChiTrongDieuKienChonDuoc()
    {
        for (var i = 0; i < 55; i++)
            _rig.SeedService(1, $"DV{i:00}");
        _rig.SeedService(1, "DV98", billType: 0);
        _rig.SeedService(1, "DV99", active: false);
        _rig.SeedService(2, "DV97");
        var service = _rig.Request(ProductServiceRig.Dept1).Service;

        var first = await service.SearchServices(new ProductServiceLookupCommand());
        var broad = await service.SearchServices(new ProductServiceLookupCommand { Key = "DV" });
        var byCode = await service.SearchServices(new ProductServiceLookupCommand { Key = " dv54 " });
        var byName = await service.SearchServices(new ProductServiceLookupCommand { Key = "Dich vu DV53" });

        first.Data!.Should().HaveCount(50);
        first.Data.Select(x => x.Code).Should().BeInAscendingOrder().And.StartWith("DV00").And.NotContain("DV54");
        broad.Data!.Should().HaveCount(50, "trần áp cho MỖI lượt, kể cả có từ khoá");
        byCode.Data!.Select(x => x.Code).Should().Equal("DV54");
        byName.Data!.Select(x => x.Code).Should().Equal("DV53");
        foreach (var hidden in new[] { "DV97", "DV98", "DV99" })
            (await service.SearchServices(new ProductServiceLookupCommand { Key = hidden })).Data!.Should().BeEmpty($"{hidden}: khách sạn khác / không ghi bill theo sản phẩm / đã ngừng");
    }

    [Fact]
    public async Task SuaSanPham_GiuLienKetToiDichVuNgoaiTrangDau()
    {
        var unit = _rig.SeedUnit("LON");
        var ids = Enumerable.Range(0, 55).Select(i => _rig.SeedService(1, $"DV{i:00}")).ToList();
        var created = await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(unit, "BIA", false, ids[0], ids[54]));
        created.ServiceIds.Should().BeEquivalentTo([ids[0], ids[54]], "bản ghi đọc mang đủ liên kết nên giao diện giữ được mục ngoài trang đầu");
        var command = ProductServiceRig.EditOf(created);
        command.Name = "Bia moi";

        var response = await _rig.Request(ProductServiceRig.Dept1).Service.Edit(command);

        response.Status.Should().BeTrue(response.Message);
        response.Data!.ServiceIds.Should().BeEquivalentTo([ids[0], ids[54]]);
        _rig.Rows($"SELECT ServiceId FROM \"ProductsService\" WHERE ProductId = {created.Id} ORDER BY ServiceId").Should().Equal($"{ids[0]}", $"{ids[54]}");
    }

    [Theory]
    [InlineData(ProductRules.LabelMinimumInventory, "Tồn tối thiểu không được vượt quá 99,999,999.99")]
    [InlineData(ProductRules.LabelMaximumInventory, "Tồn tối đa không được vượt quá 99,999,999.99")]
    public void NguongTonVuotTran_CauTuChoiKhongLapChu(string label, string expected)
    {
        ProductRules.InventoryError(100_000_000m, label).Should().Be(expected);
        ProductRules.InventoryError(ProductRules.MaxInventory, label).Should().BeNull();
    }
}
