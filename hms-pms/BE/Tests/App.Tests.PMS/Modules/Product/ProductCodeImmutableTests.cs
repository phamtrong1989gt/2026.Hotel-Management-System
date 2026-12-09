namespace App.Tests.PMS.Modules.Product;

/// <summary>Mã sản phẩm KHÔNG đổi được sau khi tạo (R-02-11-29, dev 2026-12-09): đổi Mã ở Sửa ⇒ CODE_IMMUTABLE dưới ô <c>Code</c>, không ghi nhật ký; giữ Mã thì sửa Tên được.</summary>
public sealed class ProductCodeImmutableTests : IDisposable
{
    private readonly ProductServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Sua_DoiMa_BiChan_KhongGhi_GiuMaThiSuaTenDuoc()
    {
        var unit = _rig.SeedUnit("LON");
        var service = _rig.SeedService(1, "MINIBAR");
        var product = await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(unit, "BIA", useWarehouse: false, service));
        var logs = _rig.Count($"SELECT COUNT(*) FROM \"Log\" WHERE ObjectId = '{product.Id}'");

        var current = (await _rig.Request(ProductServiceRig.Dept1).Service.GetById(product.Id)).Data!;
        var edit = ProductServiceRig.EditOf(current);
        edit.Code = "BIA2";
        var changed = await _rig.Request(ProductServiceRig.Dept1).Service.Edit(edit);
        (changed.Status, changed.Field, changed.Message).Should().Be((false, "Code", "Mã không đổi được sau khi tạo"));
        _rig.Rows($"SELECT Code FROM \"Product\" WHERE Id = {product.Id}").Should().Equal("BIA");
        _rig.Count($"SELECT COUNT(*) FROM \"Log\" WHERE ObjectId = '{product.Id}'").Should().Be(logs, "bị chặn ⇒ không ghi nhật ký");

        var rename = ProductServiceRig.EditOf(current);
        rename.Name = "Bia moi";
        var saved = await _rig.Request(ProductServiceRig.Dept1).Service.Edit(rename);
        saved.Status.Should().BeTrue(saved.Message);
    }
}
