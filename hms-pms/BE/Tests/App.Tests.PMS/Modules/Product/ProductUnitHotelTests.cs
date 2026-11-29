using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Controllers;
using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.Modules.Product;

/// <summary>
/// Đơn vị tính của sản phẩm THEO KHÁCH SẠN (A-97; R-02-11-1 / 5, R-01-03-18): đơn vị của khách sạn khác không gắn được ở Thêm / Sửa (kể cả giữ nguyên) / Nhập Excel; thao tác hàng loạt không nhận đơn vị;
/// ô chọn <c>SearchUnits</c> và tên đơn vị trên danh sách chỉ lấy trong khách sạn của vai trò.
/// </summary>
public sealed class ProductUnitHotelTests : IDisposable
{
    private readonly ProductServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task DonViKhachSanKhac_ThemVaDoiDonVi_403_KhongGhi()
    {
        var own = _rig.SeedUnit("LON");
        var foreign = _rig.SeedUnit("CHAI", hotelId: 2);
        var minibar = _rig.SeedService(1, "MINIBAR");
        var product = await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(own, "BIA", false, minibar));

        var create = _rig.Request(ProductServiceRig.Dept1);
        (await create.Service.Create(ProductServiceRig.New(foreign, "NUOC", false, minibar))).Status.Should().BeFalse();
        create.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("đơn vị tính của khách sạn khác ⇒ 403 khi Thêm");

        var edit = _rig.Request(ProductServiceRig.Dept1);
        var command = ProductServiceRig.EditOf(product);
        command.UnitId = foreign;
        (await edit.Service.Edit(command)).Status.Should().BeFalse();
        edit.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("đổi sang đơn vị của khách sạn khác ⇒ 403");

        var missing = await _rig.Request(ProductServiceRig.Dept1).Service.Create(ProductServiceRig.New(9999, "NUOC", false, minibar));
        (missing.Status, missing.Field).Should().Be((false, "UnitId"));
        _rig.Rows("SELECT Code, UnitId FROM \"Product\"").Should().Equal($"BIA|{own}");
    }

    [Fact]
    public async Task SanPhamDangMangDonViLacKhachSan_DanhSachVanTai_LuuGiuNguyenBiChan_DoiVeDonViCuaMinhDuoc()
    {
        var own = _rig.SeedUnit("LON");
        var foreign = _rig.SeedUnit("CHAI", hotelId: 2);
        var minibar = _rig.SeedService(1, "MINIBAR");
        var product = await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(own, "BIA", false, minibar));
        _rig.Execute($"UPDATE \"Product\" SET UnitId = {foreign} WHERE Id = {product.Id}");   // dữ liệu chưa chuyển theo A-97

        var page = await _rig.Request(ProductServiceRig.Dept1).Service.SearchPagedAsync(new ProductSearchPagedCommand { PageIndex = 1, PageSize = 50 });
        page.Status.Should().BeTrue(page.Message);
        var row = page.Data!.Single();
        row.UnitName.Should().BeEmpty("không lộ tên đơn vị của khách sạn khác");

        var keep = _rig.Request(ProductServiceRig.Dept1);
        var command = ProductServiceRig.EditOf(row);
        command.Name = "Bia doi ten";
        (await keep.Service.Edit(command)).Status.Should().BeFalse();
        keep.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("lưu giữ nguyên đơn vị của khách sạn khác cũng bị từ chối (A-84 mục 2)");

        command.UnitId = own;
        var fix = _rig.Request(ProductServiceRig.Dept1);
        var fixedUp = await fix.Service.Edit(command);
        fixedUp.Status.Should().BeTrue(fixedUp.Message + " " + fix.Errors);
        _rig.Rows("SELECT Name, UnitId FROM \"Product\"").Should().Equal($"Bia doi ten|{own}");
        _rig.Count($"SELECT COUNT(*) FROM \"Log\" WHERE Action = 'Đơn vị tính: ''{foreign}'' → ''Don vi LON'''").Should().Be(1, "tên đơn vị cũ không đọc chéo — ghi Id");
    }

    [Fact]
    public async Task Nhap_MaDonViTraTrongKhachSanCuaVaiTro_MaChiCoOKhachSanKhacLaLoiDong()
    {
        _rig.SeedUnit("LON", hotelId: 2);                    // CÙNG Mã ở khách sạn khác — không được chọn
        var own = _rig.SeedUnit("LON");
        _rig.SeedUnit("RIENG2", hotelId: 2);
        _rig.SeedService(1, "MINIBAR");
        object?[][] rows =
        [
            ["OK1", "Bia", "LON", 25000, 18000, 1, null, null, "MINIBAR", 1],
            ["E1", "L1", "RIENG2", 25000, 18000, 1, null, null, "MINIBAR", 1],
        ];

        var checker = _rig.Request(ProductServiceRig.Dept1);
        using var first = ProductServiceRig.ImportFile(checker.Import, rows);
        var dryRun = await checker.Import.ImportAsync(first, dryRun: true);
        var writer = _rig.Request(ProductServiceRig.Dept1);
        using var second = ProductServiceRig.ImportFile(writer.Import, rows);
        var real = await writer.Import.ImportAsync(second, dryRun: false);

        dryRun.Data!.Rows.Select(r => r.Ok).Should().Equal(true, false);
        real.Data!.Rows.Select(r => r.Ok).Should().Equal([true, false], writer.Errors);
        _rig.Rows("SELECT Code, HotelId, UnitId FROM \"Product\"").Should().Equal($"OK1|1|{own}");
    }

    [Fact]
    public async Task OChonDonVi_ChiKhachSanCuaVaiTro_GomCaNgungSuDung_SapTheoTen_ChuaGanKhachSanBiChan()
    {
        var lon = _rig.SeedUnit("LON");
        var cu = _rig.SeedUnit("CU", active: false);
        _rig.SeedUnit("CHAI", hotelId: 2);

        var response = await _rig.Request(ProductServiceRig.Dept1).Service.SearchUnits();

        response.Status.Should().BeTrue(response.Message);
        response.Data!.Select(x => (x.Id, x.Code, x.Status)).Should().Equal((cu, "CU", false), (lon, "LON", true));
        var none = _rig.Request(99);
        (await none.Service.SearchUnits()).Status.Should().BeFalse();
        none.Hotel.Violation.Should().BeOfType<HotelContextRequiredException>();
    }

    [Fact]
    public void ChiThemVaSuaNhanDonVi_ThaoTacHangLoatKhongGanDuocDonVi()
    {
        var actions = typeof(ProductController).GetMethods()
            .Where(m => m.DeclaringType == typeof(ProductController)
                        && m.GetParameters().Any(p => p.ParameterType.GetProperty("UnitId") != null))
            .Select(m => m.Name)
            .Order(StringComparer.Ordinal);

        actions.Should().Equal(["Create", "Edit"], "thêm đường ghi mang UnitId thì đường đó phải kiểm ExistsInSameHotelAsync (R-02-11-5) rồi mới sửa danh sách này");
    }
}
