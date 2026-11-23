using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using PTCore.Application;

namespace App.Tests.PMS.Modules.Service;

/// <summary>Đọc: SearchPaged (lọc Loại / Mã / Tên / Đơn vị chọn nhiều có hàng NULL, thứ tự mặc định, trần trang, nhãn hiệu lực / chưa gắn sản phẩm), hàng chip, các ô chọn và mức mặc định của khách sạn.</summary>
public sealed class ServiceReadAndLookupTests : IDisposable
{
    private readonly ServiceServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private ServiceRequest Request() => _rig.Request(ServiceServiceRig.Dept1);

    [Fact]
    public async Task SearchPaged_LocTheoLoaiMaTenDonVi_ThuTuMacDinhMaTang_GanTenPhang()
    {
        var dem = _rig.SeedUnit("DEM", "Dem");
        var kg = _rig.SeedUnit("KG", "Kilogram");
        var room = _rig.SeedType(1, "PHONG", 0, requireRoom: true);
        var mini = _rig.SeedType(1, "MINIBAR", 0);
        var pay = _rig.SeedType(1, "TIEN", 1, paymentKind: 0);
        var warehouse = _rig.SeedWarehouse(1, "KHO");
        _rig.SeedService(1, room, "B_PHONG", dem);
        _rig.SeedService(1, room, "A_PHONG", dem);
        _rig.SeedService(1, mini, "C_NUOC", kg, billType: 1, warehouseId: warehouse);
        _rig.SeedService(1, pay, "D_TIEN", null);   // dịch vụ Payment: UnitId NULL

        var all = (await Request().Service.SearchPagedAsync(new())).Data!;
        var byType = (await Request().Service.SearchPagedAsync(new ServiceSearchPagedCommand { ServiceTypeId = mini })).Data!;
        var byUnits = (await Request().Service.SearchPagedAsync(new ServiceSearchPagedCommand { UnitIds = [dem, kg] })).Data!;
        var byCode = (await Request().Service.SearchPagedAsync(new ServiceSearchPagedCommand { Code = "PHONG" })).Data!;
        var byName = (await Request().Service.SearchPagedAsync(new ServiceSearchPagedCommand { Name = "C_NUOC" })).Data!;
        var sorted = (await Request().Service.SearchPagedAsync(new ServiceSearchPagedCommand { SortBy = "Code", SortType = "desc" })).Data!;

        all.Select(x => x.Code).Should().Equal("A_PHONG", "B_PHONG", "C_NUOC", "D_TIEN");   // mặc định Mã tăng dần (R-02-10-40)
        byType.Select(x => x.Code).Should().Equal("C_NUOC");
        byUnits.Select(x => x.Code).Should().Equal("A_PHONG", "B_PHONG", "C_NUOC");          // lọc Đơn vị chọn nhiều: hàng UnitId NULL (Payment) không khớp
        byCode.Select(x => x.Code).Should().Equal("A_PHONG", "B_PHONG");
        byName.Select(x => x.Code).Should().Equal("C_NUOC");
        sorted.Select(x => x.Code).Should().Equal("D_TIEN", "C_NUOC", "B_PHONG", "A_PHONG");
        var nuoc = all.Single(x => x.Code == "C_NUOC");
        (nuoc.ServiceTypeName, nuoc.UnitName, nuoc.WarehouseName, nuoc.Nature).Should().Be(("Loai MINIBAR", "Kilogram", "Kho KHO", EServiceTypeNature.Revenue));
        all.Single(x => x.Code == "D_TIEN").Nature.Should().Be(EServiceTypeNature.Payment);
    }

    [Fact]
    public async Task SearchPaged_TranTrang100_VaNhanHieuLuc_ChuaGanSanPham()
    {
        var unit = _rig.SeedUnit("DEM", "Dem");
        var type = _rig.SeedType(1, "PHONG", 0, requireRoom: true);
        _rig.SeedBusinessDate(1, "2026-06-15");
        var notYet = _rig.SeedService(1, type, "CHUA_HL", unit, isDiscount: true);
        var expired = _rig.SeedService(1, type, "HET_HL", unit, isDiscount: true);
        var inRange = _rig.SeedService(1, type, "TRONG_HL", unit, isDiscount: true);
        var items = _rig.SeedService(1, type, "KHONG_SP", unit, billType: 1);
        var linked = _rig.SeedService(1, type, "CO_SP", unit, billType: 1);
        _rig.Execute($"UPDATE \"Service\" SET ValidFrom = '2026-07-01' WHERE Id = {notYet}");
        _rig.Execute($"UPDATE \"Service\" SET ValidTo = '2026-06-14' WHERE Id = {expired}");
        _rig.Execute($"UPDATE \"Service\" SET ValidFrom = '2026-06-01', ValidTo = '2026-06-30' WHERE Id = {inRange}");
        _rig.SeedProductLink(1, linked);

        var page = (await Request().Service.SearchPagedAsync(new ServiceSearchPagedCommand { PageSize = 5000 })).Data!;
        var by = page.ToDictionary(x => x.Code);

        (by["CHUA_HL"].IsNotYetValid, by["CHUA_HL"].IsExpired).Should().Be((true, false));
        (by["HET_HL"].IsNotYetValid, by["HET_HL"].IsExpired).Should().Be((false, true));
        (by["TRONG_HL"].IsNotYetValid, by["TRONG_HL"].IsExpired).Should().Be((false, false));
        (by["KHONG_SP"].NoProduct, by["CO_SP"].NoProduct, by["CO_SP"].ProductCount).Should().Be((true, false, 1));
        by["CHUA_HL"].NoProduct.Should().BeFalse("chỉ dịch vụ BillItems mới có nhãn «Chưa gắn sản phẩm»");
        items.Should().BeGreaterThan(0);

        _rig.Execute("DELETE FROM \"TimeSystem\"");
        var noDate = (await Request().Service.SearchPagedAsync(new())).Data!;
        noDate.Should().OnlyContain(x => !x.IsNotYetValid && !x.IsExpired, "khách sạn chưa có dòng TimeSystem ⇒ không hiện nhãn hiệu lực");
    }

    [Fact]
    public async Task Count_HangChip_BoQuaCotChip_DemTheoBoLocConLai()
    {
        var unit = _rig.SeedUnit("DEM", "Dem");
        var type = _rig.SeedType(1, "PHONG", 0);
        _rig.SeedService(1, type, "A", unit);
        _rig.SeedService(1, type, "B", unit, active: false);
        _rig.SeedService(1, type, "C", unit, active: false);

        var chips = (await Request().Service.Count(new ServiceCountCommand { Status = true, Code = "" })).Data!;   // đang chọn chip «Sử dụng» nhưng số đếm không co lại
        var filtered = (await Request().Service.Count(new ServiceCountCommand { Code = "B" })).Data!;

        chips.Single(c => c.Status is null).Count.Should().Be(3);
        chips.Single(c => c.Status == EFlagStatus.On).Count.Should().Be(1);
        chips.Single(c => c.Status == EFlagStatus.Off).Count.Should().Be(2);
        filtered.Single(c => c.Status is null).Count.Should().Be(1, "bộ lọc khác cột chip vẫn áp");
    }

    [Fact]
    public async Task CacOChon_ChiThuocKhachSanDangMo_LoaiDangSuDung_KhoDangSuDung_MucThueTheoGiaTri()
    {
        _rig.SeedType(1, "A_PHONG", 0, requireRoom: true);
        _rig.SeedType(1, "B_CU", 0, active: false);
        _rig.SeedType(2, "C_KHACH_SAN_KHAC", 0);
        _rig.SeedWarehouse(1, "K1");
        _rig.SeedWarehouse(1, "K2", active: false);
        _rig.SeedWarehouse(2, "K3");
        _rig.SeedRateLevel(1, 0, 10);
        _rig.SeedRateLevel(1, 0, 5);
        _rig.SeedRateLevel(1, 0, 8, active: false);
        _rig.SeedRateLevel(1, 1, 7.5m);
        _rig.SeedRateLevel(2, 0, 3);

        var allTypes = (await Request().Service.SearchServiceTypes(new())).Data!;
        var activeTypes = (await Request().Service.SearchServiceTypes(new ServiceTypeLookupCommand { ActiveOnly = true })).Data!;
        var searched = (await Request().Service.SearchServiceTypes(new ServiceTypeLookupCommand { Key = "cu" })).Data!;
        var warehouses = (await Request().Service.SearchWarehouses(new())).Data!;
        var taxLevels = (await Request().Service.SearchTaxLevels(new())).Data!;
        var chargeLevels = (await Request().Service.SearchChargeLevels(new())).Data!;

        allTypes.Select(x => x.Code).Should().Equal("A_PHONG", "B_CU");
        activeTypes.Select(x => x.Code).Should().Equal("A_PHONG");
        (activeTypes[0].Nature, activeTypes[0].RequireRoom).Should().Be((EServiceTypeNature.Revenue, true));
        searched.Select(x => x.Code).Should().Equal("B_CU");
        warehouses.Select(x => x.Code).Should().Equal("K1");
        taxLevels.Select(x => x.Percentage).Should().Equal(5m, 10m);   // chỉ mức Tax đang Sử dụng của khách sạn, tăng dần, KHÔNG Id
        chargeLevels.Select(x => x.Percentage).Should().Equal(7.5m);
    }

    [Fact]
    public async Task GetCreateDefaults_MucMacDinhCuaKhachSanDangMo_TrongThiNull()
    {
        _rig.Execute("UPDATE Hotel SET DefaultTaxRate = 8, DefaultServiceCharge = 5 WHERE Id = 1");

        var withDefaults = (await _rig.Request(ServiceServiceRig.Dept1).Service.GetCreateDefaults()).Data!;
        var withoutDefaults = (await _rig.Request(ServiceServiceRig.Dept2).Service.GetCreateDefaults()).Data!;

        (withDefaults.DefaultTaxRate, withDefaults.DefaultServiceCharge).Should().Be((8m, 5m));
        (withoutDefaults.DefaultTaxRate, withoutDefaults.DefaultServiceCharge).Should().Be((null, null), "khách sạn 2 để trống cột mặc định ⇒ ô để trống");
    }
}
