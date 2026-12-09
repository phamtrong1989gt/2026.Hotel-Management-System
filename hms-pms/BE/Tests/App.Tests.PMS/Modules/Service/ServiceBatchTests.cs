using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Service;

/// <summary>
/// Hàng loạt (R53): Đặt Sử dụng / Ngừng sử dụng / Xoá cùng luật bản đơn, và ĐỔI THUẾ SUẤT / PHÍ DỊCH VỤ «nhập MỘT giá trị» (GAP G1): giá trị sai miền ⇒ từ chối cả lô; dòng Payment bỏ qua kèm lý do; dòng đã đúng giá trị bỏ qua;
/// nhật ký lô = MỘT dòng tổng kết.
/// </summary>
public sealed class ServiceBatchTests : IDisposable
{
    private readonly ServiceServiceRig _rig = new();
    private readonly int _unit;
    private readonly int _revenue;
    private readonly int _payment;

    public ServiceBatchTests()
    {
        _unit = _rig.SeedUnit("DEM", "Dem");
        _revenue = _rig.SeedType(1, "PHONG", 0, requireRoom: true);
        _payment = _rig.SeedType(1, "TIEN", 1, paymentKind: 0);
    }

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task DoiThueSuatHangLoat_RevenueDoi_PaymentBoQuaKemLyDo_NhatKyMoiDongCongDongTongKet()
    {
        var a = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _revenue, _unit, "A");
        var b = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _revenue, _unit, "B");
        var pay = await _rig.CreatePaymentAsync(ServiceServiceRig.Dept1, _payment, "TM", isCash: true);
        _rig.Execute("DELETE FROM \"Log\"");

        var response = await _rig.Request(ServiceServiceRig.Dept1).Service.BatchSetTaxRateAsync(new ServiceBatchRateRequest { SelectedIds = [a, b, pay], Value = 8 });

        response.Status.Should().BeTrue(response.Message);
        response.Data!.SuccessIds.Should().BeEquivalentTo([a, b]);
        var skipped = response.Data.Failed.Should().ContainSingle().Subject;
        (skipped.Id, skipped.Code, skipped.Message).Should().Be((pay, "PAYMENT_SERVICE", "Dịch vụ thanh toán không có thuế suất / phí dịch vụ — bỏ qua"));
        _rig.Rows("SELECT Code, TaxRate, ServiceCharge, IFNULL(UpdatedUser, '') FROM \"Service\" ORDER BY Code").Should().Equal(["A|8|5|7", "B|8|5|7", "TM|0|0|"], "chỉ cột thuế suất đổi; Payment nguyên vẹn");
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(3, "MỖI dịch vụ đã đổi một dòng «cũ → mới» (decisions #22, A-143) + MỘT dòng tổng kết; dòng Payment bị bỏ qua không có dòng");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE '%BatchSetTaxRate%'").Should().Be(1);
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action = 'Thuế suất: 10 → 8'").Should().Be(2);
    }

    [Fact]
    public async Task DoiPhiDichVuHangLoat_ChiDoiCotPhi_DongDaDungGiaTriBoQua()
    {
        var a = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _revenue, _unit, "A");   // phí 5
        var b = _rig.SeedService(1, _revenue, "B", _unit);                                       // phí 5
        _rig.Execute($"UPDATE \"Service\" SET ServiceCharge = 7.5 WHERE Id = {b}");

        var response = await _rig.Request(ServiceServiceRig.Dept1).Service.BatchSetServiceChargeAsync(new ServiceBatchRateRequest { SelectedIds = [a, b], Value = 7.5m });

        response.Data!.Failed.Should().BeEmpty("dòng B đã đúng giá trị ⇒ bỏ qua (idempotent), không phải lỗi");
        _rig.Rows("SELECT Code, TaxRate, ServiceCharge, IFNULL(UpdatedUser, '') FROM \"Service\" ORDER BY Code").Should().Equal("A|10|7.5|7", "B|10|7.5|");   // B không bị ghi lại (UpdatedUser rỗng)
    }

    [Theory]
    [InlineData(null)]
    [InlineData(100.01)]
    [InlineData(-1.0)]
    [InlineData(5.555)]
    public async Task GiaTriThieuHoacSaiMien_TuChoiCaLo_KhongGhiDongNao(double? value)
    {
        var a = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _revenue, _unit, "A");

        var tax = await _rig.Request(ServiceServiceRig.Dept1).Service.BatchSetTaxRateAsync(new ServiceBatchRateRequest { SelectedIds = [a], Value = (decimal?)value });
        var charge = await _rig.Request(ServiceServiceRig.Dept1).Service.BatchSetServiceChargeAsync(new ServiceBatchRateRequest { SelectedIds = [a], Value = (decimal?)value });

        tax.Status.Should().BeFalse();
        charge.Status.Should().BeFalse();
        tax.Field.Should().Be("Value");
        if (value is not null) tax.Message.Should().Be("Thuế suất phải từ 0 đến 100");
        _rig.Rows($"SELECT TaxRate, ServiceCharge FROM \"Service\" WHERE Id = {a}").Should().Equal("10|5");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public async Task GiaTriBien0Va100_DuocChapNhan_ChoCaThueVaPhi(double value)
    {
        var a = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _revenue, _unit, "A");   // thuế 10, phí 5

        var tax = await _rig.Request(ServiceServiceRig.Dept1).Service.BatchSetTaxRateAsync(new ServiceBatchRateRequest { SelectedIds = [a], Value = (decimal)value });
        var charge = await _rig.Request(ServiceServiceRig.Dept1).Service.BatchSetServiceChargeAsync(new ServiceBatchRateRequest { SelectedIds = [a], Value = (decimal)value });

        tax.Status.Should().BeTrue(tax.Message);
        charge.Status.Should().BeTrue(charge.Message);
        tax.Data!.SuccessIds.Should().Equal(a);
        _rig.Rows($"SELECT TaxRate, ServiceCharge FROM \"Service\" WHERE Id = {a}").Should().Equal([$"{value}|{value}"], "biên 0 và 100 là giá trị HỢP LỆ (R-02-10-10/11)");
    }

    [Fact]
    public async Task Idempotency_CungKhoaValueKhac_KhongPhatLaiKetQuaCu_CungValueThiPhatLai()
    {
        var a = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _revenue, _unit, "A");   // thuế 10

        await _rig.Request(ServiceServiceRig.Dept1).Service.BatchSetTaxRateAsync(new ServiceBatchRateRequest { SelectedIds = [a], Value = 8, IdempotencyKey = "K1" });
        _rig.Execute($"UPDATE \"Service\" SET TaxRate = 3 WHERE Id = {a}");   // người khác đổi lại giữa hai lần gửi

        var replay = await _rig.Request(ServiceServiceRig.Dept1).Service.BatchSetTaxRateAsync(new ServiceBatchRateRequest { SelectedIds = [a], Value = 8, IdempotencyKey = "K1" });
        var afterReplay = _rig.Rows($"SELECT TaxRate FROM \"Service\" WHERE Id = {a}");
        var different = await _rig.Request(ServiceServiceRig.Dept1).Service.BatchSetTaxRateAsync(new ServiceBatchRateRequest { SelectedIds = [a], Value = 9, IdempotencyKey = "K1" });

        replay.Status.Should().BeTrue(replay.Message);
        afterReplay.Should().Equal(["3"], "cùng khoá + cùng Value ⇒ PHÁT LẠI kết quả cũ, không ghi lại");
        different.Data!.SuccessIds.Should().Equal(a);
        _rig.Rows($"SELECT TaxRate FROM \"Service\" WHERE Id = {a}").Should().Equal(["9"], "cùng khoá + Value KHÁC ⇒ KHÔNG phát lại (lõi băm thân thiếu Value — đã vòng trong module)");
    }

    [Fact]
    public async Task NgungSuDungHangLoat_DongDangGanBiChanBoundToConfig_DongKhacVanXuLy()
    {
        var bound = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _revenue, _unit, "GAN");
        var used = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _revenue, _unit, "DUNG");
        var free = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _revenue, _unit, "TRONG");
        _rig.SeedBinding(1, HotelServiceBindingCodes.RoomDay, bound);
        _rig.SeedTransaction(1, used);

        var response = await _rig.Request(ServiceServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [bound, used, free] });

        response.Data!.SuccessIds.Should().BeEquivalentTo([used, free]);
        var failure = response.Data.Failed.Should().ContainSingle().Subject;
        (failure.Id, failure.Code).Should().Be((bound, "BOUND_TO_CONFIG"));
        _rig.Rows("SELECT Code, Status FROM \"Service\" ORDER BY Code").Should().Equal("DUNG|0", "GAN|1", "TRONG|0");

        var again = await _rig.Request(ServiceServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [used, free] });
        again.Data!.Failed.Should().BeEmpty("dòng đã Ngừng sử dụng ⇒ bỏ qua, không lỗi");
    }

    [Fact]
    public async Task DatSuDungHangLoat_LoaiChaNgungHoacKhoNgung_BiChan_DongKhacBat()
    {
        var stoppedType = _rig.SeedType(1, "CU", 0, active: false);
        var warehouse = _rig.SeedWarehouse(1, "KHO", active: false);
        var underStoppedType = _rig.SeedService(1, stoppedType, "LOAI_NGUNG", _unit, active: false);
        var withStoppedWarehouse = _rig.SeedService(1, _revenue, "KHO_NGUNG", _unit, billType: 1, warehouseId: warehouse, active: false);
        var ok = _rig.SeedService(1, _revenue, "OK", _unit, active: false);

        var response = await _rig.Request(ServiceServiceRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [underStoppedType, withStoppedWarehouse, ok] });

        response.Data!.SuccessIds.Should().Equal(ok);
        response.Data.Failed.Select(f => (f.Id, f.Code)).Should().BeEquivalentTo([(underStoppedType, "PARENT_INACTIVE_REENABLE"), (withStoppedWarehouse, "WAREHOUSE_INACTIVE_REENABLE")]);
    }

    [Fact]
    public async Task XoaHangLoat_ChanDongGanVaDongConGiaoDich_XoaDongSach_KemProductsService()
    {
        var bound = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _revenue, _unit, "GAN");
        var used = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _revenue, _unit, "DUNG");
        var clean = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _revenue, _unit, "SACH");
        var clean2 = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _revenue, _unit, "SACH2");
        _rig.SeedBinding(1, HotelServiceBindingCodes.RoomDay, bound);
        _rig.SeedTransaction(1, used);
        _rig.SeedProductLink(5, clean);
        _rig.SeedProductLink(6, clean2);
        _rig.SeedProductLink(7, clean2);
        _rig.SeedProductLink(8, used);   // dòng bị chặn ⇒ liên kết của nó phải còn nguyên

        var response = await _rig.Request(ServiceServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [bound, used, clean, clean2], ConfirmIrreversible = true });

        response.Data!.SuccessIds.Should().BeEquivalentTo([clean, clean2]);
        response.Data.Failed.Select(f => (f.Id, f.Code)).Should().BeEquivalentTo([(bound, "BOUND_TO_CONFIG"), (used, "IN_USE")]);
        _rig.Rows("SELECT Code FROM \"Service\" ORDER BY Code").Should().Equal("DUNG", "GAN");
        _rig.Rows("SELECT ProductId, ServiceId FROM \"ProductsService\"").Should().Equal([$"8|{used}"], "liên kết của HAI dịch vụ đã xoá (cả lô) bị xoá cùng; dòng bị chặn giữ nguyên");
    }
}
