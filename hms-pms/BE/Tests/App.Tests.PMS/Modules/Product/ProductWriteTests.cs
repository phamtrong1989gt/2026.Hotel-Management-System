using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.Modules.Product;

/// <summary>Luật ghi trọng yếu của module Sản phẩm: giao dịch Thêm + Kho chính, đổi giá riêng, khoá đơn vị / chặn xoá theo tham chiếu, cách ly khách sạn (F-02-11).</summary>
public sealed class ProductWriteTests : IDisposable
{
    private readonly ProductServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Them_GhiSanPhamLienKetVaKhoChinh_TrongKhachSanCuaVaiTro_KhachSanDaCoKhoThiKhongTaoThem()
    {
        var unit = _rig.SeedUnit("LON", hotelId: 2);
        var minibar = _rig.SeedService(2, "MINIBAR");
        var first = await _rig.CreateAsync(ProductServiceRig.Dept2, ProductServiceRig.New(unit, "  BIA33  ", useWarehouse: true, minibar));
        await _rig.CreateAsync(ProductServiceRig.Dept2, ProductServiceRig.New(unit, "NUOC", useWarehouse: true, minibar));

        first.Code.Should().Be("BIA33", "Mã được cắt khoảng trắng (R-02-11-2)");
        first.ServiceIds.Should().Equal(minibar);
        _rig.Rows("SELECT Code, HotelId, CreatedUser FROM \"Product\" ORDER BY Code").Should().Equal("BIA33|2|7", "NUOC|2|7");
        _rig.Count("SELECT COUNT(*) FROM \"ProductsService\"").Should().Be(2);
        _rig.Rows("SELECT HotelId, Code, Name, IsActive FROM \"Warehouse\"").Should().Equal("2|KHO_CHINH|Kho chính|1");   // đúng MỘT kho (R-02-11-11)
    }

    [Theory]
    [InlineData(1, true, "BillType 0")]
    [InlineData(0, false, "ngừng sử dụng")]
    public async Task Them_DichVuKhongHopLe_HoacKhongCoDichVu_TuChoi_KhongGhi(int active, bool defaultBillType, string reason)
    {
        var unit = _rig.SeedUnit("LON");
        var bad = _rig.SeedService(1, "XAU", billType: (byte)(defaultBillType ? 0 : 1), active: active == 1);
        var request = _rig.Request(ProductServiceRig.Dept1);

        var invalid = await request.Service.Create(ProductServiceRig.New(unit, "BIA", true, bad));
        var none = await request.Service.Create(ProductServiceRig.New(unit, "BIA", true));

        invalid.Status.Should().BeFalse(reason);
        invalid.Field.Should().Be("ServiceIds");
        none.Message.Should().Be("Chọn ít nhất một dịch vụ cho sản phẩm");
        _rig.Count("SELECT COUNT(*) FROM \"Product\"").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"Warehouse\"").Should().Be(0, "không lưu sản phẩm thì không tạo kho");
    }

    [Fact]
    public async Task DichVuKhachSanKhac_BiTuChoi403_VaBanGhiKhachSanKhacKhongDocDuoc()
    {
        var unit = _rig.SeedUnit("LON");
        var mine = _rig.SeedService(1, "MINIBAR");
        var other = _rig.SeedService(2, "MINIBAR2");
        var product = await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(unit, "BIA", false, mine));
        var create = _rig.Request(ProductServiceRig.Dept1);
        (await create.Service.Create(ProductServiceRig.New(unit, "NUOC", false, mine, other))).Status.Should().BeFalse();
        create.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("dịch vụ liên kết của khách sạn khác ⇒ 403 (R-02-11-1)");

        var read = _rig.Request(ProductServiceRig.Dept2);
        var got = await read.Service.GetById(product.Id);
        got.Status.Should().BeFalse();
        got.Data.Should().BeNull("không trả dữ liệu của khách sạn khác");
        read.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("đọc theo Id sản phẩm khách sạn khác ⇒ 403");

        var pricing = _rig.Request(ProductServiceRig.Dept2);
        (await pricing.Service.EditPricing(new EditProductPricingCommand { Id = product.Id, Price = 1, ImportPrice = 1, UseWarehouse = true })).Status.Should().BeFalse();
        pricing.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("đổi giá sản phẩm khách sạn khác ⇒ 403");

        var remove = _rig.Request(ProductServiceRig.Dept2);
        (await remove.Service.Delete(product.Id)).Status.Should().BeFalse();
        remove.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("xoá sản phẩm khách sạn khác ⇒ 403");

        (await _rig.Request(ProductServiceRig.Dept2).Service.SearchPagedAsync(new ProductSearchPagedCommand { PageIndex = 1, PageSize = 50 })).Data.Should().BeEmpty();
        _rig.Rows("SELECT Code, HotelId, Price FROM \"Product\"").Should().Equal("BIA|1|25000");
        _rig.Count("SELECT COUNT(*) FROM \"Warehouse\"").Should().Be(0);
    }

    [Fact]
    public async Task Sua_KhongDoiGiaVaCoKho_DoiLienKet_NhatKyTungTruong_TrungTenBaoDungO()
    {
        var unit = _rig.SeedUnit("LON");
        var minibar = _rig.SeedService(1, "MINIBAR");
        var bar = _rig.SeedService(1, "BAR");
        var product = await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(unit, "BIA", false, minibar));
        await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(unit, "NUOC", false, minibar));

        var duplicate = ProductServiceRig.EditOf(product);
        duplicate.Name = "SAN PHAM NUOC";
        var rejected = await _rig.Request(ProductServiceRig.Dept1).Service.Edit(duplicate);
        (rejected.Status, rejected.Message, rejected.Field).Should().Be((false, "Tên đã tồn tại", "Name"));

        var edit = ProductServiceRig.EditOf(product);
        edit.Name = "Bia moi";
        edit.ServiceIds = [bar];
        var response = await _rig.Request(ProductServiceRig.Dept1).Service.Edit(edit);

        response.Status.Should().BeTrue(response.Message);
        response.Data!.ServiceIds.Should().Equal(bar);
        _rig.Rows($"SELECT Name, Price, ImportPrice, UseWarehouse, UpdatedUser FROM \"Product\" WHERE Id = {product.Id}").Should().Equal("Bia moi|25000|18000|0|7");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Tên: %' OR Action LIKE 'Dịch vụ liên kết: %'").Should().Be(2);
    }

    [Fact]
    public async Task DoiGia_MotDongNhatKyMoiTruongDoi_KhongDoiThiKhongGhi_BatCoKhoThiNhacVaTaoKho()
    {
        var unit = _rig.SeedUnit("LON");
        var minibar = _rig.SeedService(1, "MINIBAR");
        var product = await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(unit, "BIA", false, minibar));
        var logs = _rig.Count("SELECT COUNT(*) FROM \"Log\"");

        var same = await _rig.Request(ProductServiceRig.Dept1).Service.EditPricing(new EditProductPricingCommand { Id = product.Id, Price = 25000, ImportPrice = 18000, UseWarehouse = false });
        same.Status.Should().BeTrue(same.Message);
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(logs, "không đổi giá trị thì không ghi (R-02-11-17)");

        var odd = await _rig.Request(ProductServiceRig.Dept1).Service.EditPricing(new EditProductPricingCommand { Id = product.Id, Price = 25000.5m, ImportPrice = 18000, UseWarehouse = false });
        (odd.Status, odd.Field).Should().Be((false, "Price"));

        var changed = await _rig.Request(ProductServiceRig.Dept1).Service.EditPricing(new EditProductPricingCommand { Id = product.Id, Price = 26000, ImportPrice = 18000, UseWarehouse = true });

        changed.Status.Should().BeTrue(changed.Message);
        changed.Data!.NeedsOpeningStock.Should().BeTrue("Không → Có (R-02-11-18)");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action IN ('Giá bán: 25000 → 26000', 'Theo dõi tồn kho: Không → Có')").Should().Be(2);
        _rig.Count("SELECT COUNT(*) FROM \"Warehouse\" WHERE HotelId = 1 AND Code = 'KHO_CHINH'").Should().Be(1);
    }

    [Fact]
    public async Task ConThamChieu_ChanDoiDonVi_ChanXoa_HetThamChieuThiXoaCaLienKet()
    {
        var unit = _rig.SeedUnit("LON");
        var other = _rig.SeedUnit("CHAI");
        var minibar = _rig.SeedService(1, "MINIBAR");
        var product = await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(unit, "BIA", false, minibar));
        _rig.SeedStockMovement(1, product.Id);
        _rig.SeedStockCountLine(1, product.Id);

        var edit = ProductServiceRig.EditOf(product);
        edit.UnitId = other;
        var locked = await _rig.Request(ProductServiceRig.Dept1).Service.Edit(edit);
        var inUse = await _rig.Request(ProductServiceRig.Dept1).Service.Delete(product.Id);

        locked.Message.Should().StartWith("Không thể đổi vì đã có 2 bản ghi khác sử dụng").And.Contain("Biến động kho: 1").And.Contain("Dòng kiểm kê: 1");
        inUse.Message.Should().Be("Không thể xoá vì đã có 2 bản ghi khác sử dụng");
        _rig.Rows("SELECT UnitId FROM \"Product\"").Should().Equal(unit.ToString());

        _rig.Execute("DELETE FROM \"StockMovement\"; DELETE FROM \"StockCountLine\"");
        var deleted = await _rig.Request(ProductServiceRig.Dept1).Service.Delete(product.Id);

        deleted.Status.Should().BeTrue(deleted.Message);
        _rig.Count("SELECT COUNT(*) FROM \"Product\"").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"ProductsService\"").Should().Be(0);
    }
}
