using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Controllers;
using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.Modules.Service;

/// <summary>
/// Đơn vị tính của dịch vụ THEO KHÁCH SẠN (A-97; R-02-10-1 / 8, R-01-03-18): đơn vị của khách sạn khác không gắn được ở Thêm / Sửa (kể cả giữ nguyên); thao tác hàng loạt không nhận đơn vị;
/// ô chọn <c>SearchUnits</c> và tên đơn vị trên danh sách chỉ lấy trong khách sạn của vai trò. (Nhập Excel tra Mã đơn vị theo khách sạn: <see cref="ServiceImportScopeTests"/>.)
/// </summary>
public sealed class ServiceUnitHotelTests : IDisposable
{
    private readonly ServiceServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task DonViKhachSanKhac_ThemVaDoiDonVi_403_KhongGhi()
    {
        var own = _rig.SeedUnit("DEM", "Dem");
        var foreign = _rig.SeedUnit("GIO", "Gio", hotelId: 2);
        var type = _rig.SeedType(1, "PHONG", 0);
        var service = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, type, own, "TP");

        var create = _rig.Request(ServiceServiceRig.Dept1);
        (await create.Service.Create(ServiceServiceRig.NewRevenue(type, foreign, "TP2"))).Status.Should().BeFalse();
        create.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("đơn vị tính của khách sạn khác ⇒ 403 khi Thêm");

        var edit = _rig.Request(ServiceServiceRig.Dept1);
        var command = ServiceServiceRig.EditOf((await _rig.Request(ServiceServiceRig.Dept1).Service.GetById(service)).Data!);
        command.UnitId = foreign;
        (await edit.Service.Edit(command)).Status.Should().BeFalse();
        edit.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("đổi sang đơn vị của khách sạn khác ⇒ 403");

        var missing = await _rig.Request(ServiceServiceRig.Dept1).Service.Create(ServiceServiceRig.NewRevenue(type, 9999, "TP3"));
        (missing.Status, missing.Field).Should().Be((false, "UnitId"));
        _rig.Rows("SELECT Code, UnitId FROM \"Service\"").Should().Equal($"TP|{own}");
    }

    [Fact]
    public async Task DichVuDangMangDonViLacKhachSan_DanhSachVanTai_LuuGiuNguyenBiChan_DoiVeDonViCuaMinhDuoc()
    {
        var own = _rig.SeedUnit("DEM", "Dem");
        var foreign = _rig.SeedUnit("GIO", "Gio", hotelId: 2);
        var type = _rig.SeedType(1, "PHONG", 0);
        var service = _rig.SeedService(1, type, "TP", foreign);   // dữ liệu chưa chuyển theo A-97

        var page = await _rig.Request(ServiceServiceRig.Dept1).Service.SearchPagedAsync(new ServiceSearchPagedCommand());
        page.Status.Should().BeTrue(page.Message);
        page.Data!.Single().UnitName.Should().BeEmpty("không lộ tên đơn vị của khách sạn khác");

        var keep = _rig.Request(ServiceServiceRig.Dept1);
        var command = ServiceServiceRig.EditOf(page.Data!.Single());
        command.Name = "Doi ten";
        (await keep.Service.Edit(command)).Status.Should().BeFalse();
        keep.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("lưu giữ nguyên đơn vị của khách sạn khác cũng bị từ chối (A-84 mục 2)");

        command.UnitId = own;
        var fix = _rig.Request(ServiceServiceRig.Dept1);
        var fixedUp = await fix.Service.Edit(command);
        fixedUp.Status.Should().BeTrue(fixedUp.Message + " " + fix.Errors);
        _rig.Rows($"SELECT Name, UnitId FROM \"Service\" WHERE Id = {service}").Should().Equal($"Doi ten|{own}");
    }

    [Fact]
    public async Task OChonDonVi_ChiKhachSanCuaVaiTro_GomCaNgungSuDung_SapTheoTen_ChuaGanKhachSanBiChan()
    {
        var gio = _rig.SeedUnit("GIO", "Giờ");
        var dem = _rig.SeedUnit("DEM", "Đêm", active: false);
        var cai = _rig.SeedUnit("CAI", "Cái");
        _rig.SeedUnit("LON", "Lon", hotelId: 2);

        var response = await _rig.Request(ServiceServiceRig.Dept1).Service.SearchUnits();

        response.Status.Should().BeTrue(response.Message);
        response.Data!.Select(x => (x.Id, x.Status)).Should().Equal([(cai, true), (dem, false), (gio, true)], "Tên tăng dần theo bảng so sánh tiếng Việt: Cái, Đêm, Giờ (R-01-03-18)");
        var none = _rig.Request(99);
        (await none.Service.SearchUnits()).Status.Should().BeFalse();
        none.Hotel.Violation.Should().BeOfType<HotelContextRequiredException>();
    }

    [Fact]
    public void ChiThemVaSuaNhanDonVi_ThaoTacHangLoatKhongGanDuocDonVi()
    {
        var actions = typeof(ServiceController).GetMethods()
            .Where(m => m.DeclaringType == typeof(ServiceController)
                        && m.GetParameters().Any(p => p.ParameterType.GetProperty("UnitId") != null))
            .Select(m => m.Name)
            .Order(StringComparer.Ordinal);

        actions.Should().Equal(["Create", "Edit"], "thêm đường ghi mang UnitId thì đường đó phải kiểm ExistsInSameHotelAsync (R-02-10-8) rồi mới sửa danh sách này");
    }
}
