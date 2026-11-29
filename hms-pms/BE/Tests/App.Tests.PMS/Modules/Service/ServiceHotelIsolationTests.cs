using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Service;

/// <summary>Cô lập HAI khách sạn (A-10, R-02-10-1, test M15 số 4): người dùng khách sạn A không đọc / sửa / xoá / đổi giá được dịch vụ của khách sạn B; khoá ngoại sang khách sạn khác bị 403.</summary>
public sealed class ServiceHotelIsolationTests : IDisposable
{
    private readonly ServiceServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task KhachSanA_KhongDocSuaXoaDoiGiaDuocDichVuCuaKhachSanB()
    {
        var unit = _rig.SeedUnit("DEM", "Dem");
        var unitB = _rig.SeedUnit("DEM", "Dem", hotelId: 2);
        var typeB = _rig.SeedType(2, "PHONG", 0);
        var typeA = _rig.SeedType(1, "PHONG", 0);
        var serviceB = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept2, typeB, unitB, "TP_B");
        await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, typeA, unit, "TP_A");

        var read = _rig.Request(ServiceServiceRig.Dept1);
        var got = await read.Service.GetById(serviceB);
        got.Status.Should().BeFalse();
        got.Data.Should().BeNull("không trả dữ liệu của khách sạn khác");
        read.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("đọc theo Id dịch vụ khách sạn khác ⇒ 403 (HOTEL_ACCESS_DENIED)");

        var edit = _rig.Request(ServiceServiceRig.Dept1);
        (await edit.Service.Edit(new EditServiceCommand { Id = serviceB, Code = "TP_B", Name = "Bi doi ten", UnitId = unit, Status = true })).Status.Should().BeFalse();
        edit.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("sửa dịch vụ khách sạn khác ⇒ 403");

        var pricing = _rig.Request(ServiceServiceRig.Dept1);
        (await pricing.Service.ChangePricing(new ChangeServicePricingCommand { Id = serviceB, Price = 1, TaxRate = 1, ServiceCharge = 1, IsNET = false })).Status.Should().BeFalse();
        pricing.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("đổi giá dịch vụ khách sạn khác ⇒ 403");

        var remove = _rig.Request(ServiceServiceRig.Dept1);
        (await remove.Service.Delete(serviceB)).Status.Should().BeFalse();
        remove.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("xoá dịch vụ khách sạn khác ⇒ 403");

        _rig.Rows($"SELECT Code, Name, HotelId, Price, IFNULL(UpdatedUser, '') FROM \"Service\" WHERE Id = {serviceB}")
            .Should().Equal(["TP_B|Dich vu TP_B|2|100000|"], "hàng của khách sạn B không bị đổi / xoá");

        var list = await _rig.Request(ServiceServiceRig.Dept1).Service.SearchPagedAsync(new());
        list.Data!.Select(x => x.Code).Should().Equal("TP_A");   // hàm theo điều kiện chỉ LỌC
        var chips = await _rig.Request(ServiceServiceRig.Dept1).Service.Count(new());
        chips.Data!.Single(c => c.Status is null).Count.Should().Be(1, "hàng chip chỉ đếm dịch vụ của khách sạn đang làm việc");
    }

    [Fact]
    public async Task Them_LoaiDichVuHoacKhoCuaKhachSanKhac_403_KhongGhi()
    {
        var unit = _rig.SeedUnit("DEM", "Dem");
        var typeB = _rig.SeedType(2, "PHONG", 0);
        var typeA = _rig.SeedType(1, "PHONG", 0);
        var warehouseB = _rig.SeedWarehouse(2, "KHO_B");

        var foreignType = _rig.Request(ServiceServiceRig.Dept1);
        (await foreignType.Service.Create(ServiceServiceRig.NewRevenue(typeB, unit, "X1"))).Status.Should().BeFalse();
        foreignType.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("ServiceTypeId của khách sạn khác ⇒ 403 (RequireSameHotelAsync)");

        var foreignWarehouse = _rig.Request(ServiceServiceRig.Dept1);
        var command = ServiceServiceRig.NewRevenue(typeA, unit, "X2");
        command.BillType = EBillType.BillItems;
        command.WarehouseId = warehouseB;
        (await foreignWarehouse.Service.Create(command)).Status.Should().BeFalse();
        foreignWarehouse.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("WarehouseId của khách sạn khác ⇒ 403");

        _rig.Count("SELECT COUNT(*) FROM \"Service\"").Should().Be(0, "không dòng nào được ghi");
    }

    [Fact]
    public async Task DemThamChieu_IdKhachSanKhac_403_VaDemChiTrongKhachSanCuaMinh()
    {
        var unit = _rig.SeedUnit("DEM", "Dem");
        var unitB = _rig.SeedUnit("DEM", "Dem", hotelId: 2);
        var typeA = _rig.SeedType(1, "PHONG", 0);
        var typeB = _rig.SeedType(2, "PHONG", 0);
        var own = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, typeA, unit, "TP_A");
        var foreign = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept2, typeB, unitB, "TP_B");
        _rig.SeedTransaction(1, own);
        _rig.SeedTransaction(2, foreign);
        _rig.SeedTransaction(2, own);   // giao dịch của khách sạn KHÁC trỏ cùng Id — bảng có phạm vi nên KHÔNG tính

        var single = _rig.Request(ServiceServiceRig.Dept1);
        var singleResult = await single.Service.CountReferences(foreign);
        singleResult.Status.Should().BeFalse();
        singleResult.Data.Should().BeNull("không trả số đếm của khách sạn khác");
        single.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();

        var batch = _rig.Request(ServiceServiceRig.Dept1);
        var batchResult = await batch.Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [own, foreign] });
        batchResult.Status.Should().BeFalse();
        batchResult.Data.Should().BeNull("không trả một phần");
        batch.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();

        var ok = await _rig.Request(ServiceServiceRig.Dept1).Service.CountReferences(own);
        var row = ok.Data!.Should().ContainSingle().Subject;
        (row.TableName, row.Count, row.ActiveCount).Should().Be(("Transaction", 1, 0), "chỉ giao dịch của khách sạn 1 được tính");
    }

    [Fact]
    public async Task HangLoat_IdKhachSanKhac_TungDongNotFound_HangCuaKhachSanBNguyenVen()
    {
        var unit = _rig.SeedUnit("DEM", "Dem");
        var own = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _rig.SeedType(1, "PHONG", 0), unit, "TP_A");
        var foreign = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept2, _rig.SeedType(2, "PHONG", 0), _rig.SeedUnit("DEM", "Dem", hotelId: 2), "TP_B");
        var before = _rig.Rows($"SELECT Code, TaxRate, Status, IFNULL(UpdatedUser, '') FROM \"Service\" WHERE Id = {foreign}");

        var deactivate = await _rig.Request(ServiceServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [own, foreign] });
        deactivate.Data!.SuccessIds.Should().Equal(own);
        deactivate.Data.Failed.Should().ContainSingle(f => f.Id == foreign && f.Code == "NOT_FOUND");

        var tax = await _rig.Request(ServiceServiceRig.Dept1).Service.BatchSetTaxRateAsync(new ServiceBatchRateRequest { SelectedIds = [own, foreign], Value = 8 });
        tax.Data!.SuccessIds.Should().Equal(own);
        tax.Data.Failed.Should().ContainSingle(f => f.Id == foreign && f.Code == "NOT_FOUND");

        var delete = await _rig.Request(ServiceServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [foreign], ConfirmIrreversible = true });
        delete.Data!.SuccessIds.Should().BeEmpty();
        delete.Data.Failed.Should().ContainSingle(f => f.Id == foreign && f.Code == "NOT_FOUND");

        _rig.Rows($"SELECT Code, TaxRate, Status, IFNULL(UpdatedUser, '') FROM \"Service\" WHERE Id = {foreign}").Should().Equal(before, "hàng của khách sạn B không bị đụng");
    }
}
