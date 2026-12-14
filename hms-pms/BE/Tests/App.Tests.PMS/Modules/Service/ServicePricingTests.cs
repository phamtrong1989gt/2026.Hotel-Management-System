using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Service;

/// <summary>Đổi giá, thuế, phí (quyền riêng ChangePricing — R-02-10-15…18): chỉ Revenue, MỘT dòng nhật ký mỗi trường đổi, không đổi gì ⇒ không ghi, IsNET → false bị chặn khi đang gán CANCEL_FEE / COMPENSATION.</summary>
public sealed class ServicePricingTests : IDisposable
{
    private readonly ServiceServiceRig _rig = new();
    private readonly int _unit;
    private readonly int _type;

    public ServicePricingTests()
    {
        _unit = _rig.SeedUnit("DEM", "Dem");
        _type = _rig.SeedType(1, "PHONG", 0, requireRoom: true);
    }

    public void Dispose() => _rig.Dispose();

    private ChangeServicePricingCommand Change(int id, decimal price = 100000, decimal tax = 10, decimal charge = 5, bool net = true)
        => new() { Id = id, Price = price, TaxRate = tax, ServiceCharge = charge, IsNET = net, ExpectedUpdatedDate = _rig.StampOf(id) };   // như hộp Đổi giá: gửi lại mốc vừa nạp (A-142)

    [Fact]
    public async Task DoiGiaThueSuatPhi_MotDongNhatKyMoiTruongDoi_VaChiGhiTruongDoi()
    {
        var id = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "TP");
        _rig.Execute("DELETE FROM \"Log\"");   // chỉ soi nhật ký của lần đổi giá

        var response = await _rig.Request(ServiceServiceRig.Dept1).Service.ChangePricing(Change(id, price: 120000, tax: 8, charge: 7.5m, net: false));

        response.Status.Should().BeTrue(response.Message);
        _rig.Rows($"SELECT Price, TaxRate, ServiceCharge, IsNET, UpdatedUser FROM \"Service\" WHERE Id = {id}").Should().Equal("120000|8|7.5|0|7");
        _rig.Rows("SELECT Action FROM \"Log\" ORDER BY Id").Should().Equal(
            "Giá: 100.000 → 120.000", "Thuế suất: 10 → 8", "Phí dịch vụ: 5 → 7,5", "Giá đã gồm thuế phí: Có → Không");

        _rig.Execute("DELETE FROM \"Log\"");
        var onlyTax = await _rig.Request(ServiceServiceRig.Dept1).Service.ChangePricing(Change(id, price: 120000, tax: 10, charge: 7.5m, net: false));
        onlyTax.Status.Should().BeTrue();
        _rig.Rows("SELECT Action FROM \"Log\"").Should().Equal(["Thuế suất: 8 → 10"], "chỉ trường đổi mới có dòng nhật ký (R-02-10-17)");
    }

    [Fact]
    public async Task KhongDoiGiTriNaoCa_KhongGhiCsdl_KhongNhatKy()
    {
        var id = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "TP");
        _rig.Execute("DELETE FROM \"Log\"");

        var response = await _rig.Request(ServiceServiceRig.Dept1).Service.ChangePricing(Change(id));

        response.Status.Should().BeTrue();
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(0);
        _rig.Count($"SELECT COUNT(*) FROM \"Service\" WHERE Id = {id} AND UpdatedUser IS NOT NULL").Should().Be(0, "không đổi ⇒ không điền UpdatedDate / UpdatedUser");
    }

    [Fact]
    public async Task DichVuPayment_KhongCoNutDoiGia_BiTuChoi()
    {
        var payment = _rig.SeedType(1, "TIEN", 1, paymentKind: 0);
        var id = await _rig.CreatePaymentAsync(ServiceServiceRig.Dept1, payment, "TM", isCash: true);

        var response = await _rig.Request(ServiceServiceRig.Dept1).Service.ChangePricing(Change(id, price: 5));

        (response.Status, response.Message).Should().Be((false, "Chỉ dịch vụ doanh thu mới đổi giá, thuế, phí"));
        _rig.Count($"SELECT Price FROM \"Service\" WHERE Id = {id}").Should().Be(0);
    }

    [Theory]
    [InlineData(100.5, 10, 5, "Giá phải là số nguyên đồng từ 0 đến 9.999.999.999.999", "Price")]
    [InlineData(100, 101, 5, "Thuế suất phải từ 0 đến 100", "TaxRate")]
    [InlineData(100, 10, 5.555, "Phí dịch vụ tối đa 2 chữ số thập phân", "ServiceCharge")]
    public async Task GiaTriSaiMien_BiTuChoiDuoiDungO_KhongGhi(double price, double tax, double charge, string message, string field)
    {
        var id = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "TP");

        var response = await _rig.Request(ServiceServiceRig.Dept1).Service.ChangePricing(Change(id, (decimal)price, (decimal)tax, (decimal)charge));

        (response.Status, response.Message, response.Field).Should().Be((false, message, field));
        _rig.Rows($"SELECT Price, TaxRate, ServiceCharge FROM \"Service\" WHERE Id = {id}").Should().Equal("100000|10|5");
    }

    [Fact]
    public async Task IsNetVeFalse_ChanKhiDangGanCancelFeeHoacCompensation_ConGanRoomDayThiDuoc()
    {
        var cancelFee = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "PHI_HUY");
        var roomDay = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "TIEN_PHONG");
        _rig.SeedBinding(1, HotelServiceBindingCodes.CancelFee, cancelFee);
        _rig.SeedBinding(1, HotelServiceBindingCodes.RoomDay, roomDay);

        var blocked = await _rig.Request(ServiceServiceRig.Dept1).Service.ChangePricing(Change(cancelFee, net: false));
        var allowed = await _rig.Request(ServiceServiceRig.Dept1).Service.ChangePricing(Change(roomDay, net: false));

        (blocked.Status, blocked.Field, blocked.Message).Should().Be((false, "IsNET", "Dịch vụ đang được gán cho cấu hình CANCEL_FEE nên phải giữ IsNET bật"));
        allowed.Status.Should().BeTrue(allowed.Message);
        _rig.Rows($"SELECT IsNET FROM \"Service\" WHERE Id IN ({cancelFee}, {roomDay}) ORDER BY Id").Should().Equal("1", "0");
    }
}
