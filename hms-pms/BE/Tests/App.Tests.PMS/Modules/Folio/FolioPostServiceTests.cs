using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀNH VI K13 ghi dịch vụ (F-08-02; R-08-02-3…23, vòng sửa #31 — dev chốt làm test hành vi cho đường ghi tiền): thuế / phí / chiết khấu THỰC GHI, snapshot, trần số lượng CF-43, mã gán đặc biệt, phòng-đơn đã Checkout.
/// Mỗi ca có ĐỘT BIẾN chứng minh bắt được (xem báo cáo vòng sửa): đổi thuế suất, bỏ trần, bỏ chặn mã gán, bỏ kiểm trạng thái phòng.
/// </summary>
public sealed class FolioPostServiceTests : IDisposable
{
    private readonly FolioRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task GhiDichVu_ThuePhiChietKhau_ThucGhi_VaSnapshot_KhongCaKhongPaymentRef()
    {
        var service = _rig.SeedService(_rig.RevenueType, "GIAT", "Giặt ủi", price: 100_000m, tax: 10m, charge: 5m);
        await _rig.Shift.OpenAsync(FolioRig.Owner, 1_000_000m);
        var request = _rig.Request(FolioRig.Owner);

        var id = await _rig.PostAsync(request, service, 2m, "svc-1", discountRate: 10m);

        var row = (await request.RowsAsync()).Single(x => x.Id == id);
        row.Quantity.Should().Be(2m);
        row.Price.Should().Be(100_000m);
        row.TotalDiscount.Should().Be(20_000m);       // 10% của 200,000
        row.TotalFirstTax.Should().Be(180_000m);
        row.TotalService.Should().Be(9_000m);         // 5% của 180,000
        row.TotalTax.Should().Be(18_900m);            // 10% của (180,000 + 9,000)
        row.Total.Should().Be(207_900m);
        row.TaxRate.Should().Be(10m);                 // snapshot dịch vụ lúc ghi
        row.ServiceRate.Should().Be(5m);
        row.ServiceName.Should().Be("Giặt ủi");
        row.Nature.Should().Be(0);
        row.ShiftId.Should().BeNull("Revenue KHÔNG gắn ca dù người ghi có ca mở (R-08-02-22)");
        row.PaymentRef.Should().BeNull();
        row.IsCash.Should().BeFalse();
        row.PostMode.Should().Be(0);
        row.DateSystem.Should().Be(FolioRig.Today);
        row.CreatedUser.Should().Be(FolioRig.Owner);
        row.HotelId.Should().Be(1);
    }

    [Fact]
    public async Task SoLuong_VuotTranCf43_BiChan_DungTranThiDuoc()
    {
        var request = _rig.Request(FolioRig.Owner);

        var over = await request.Service.PostService(_rig.Service(_rig.WaterService, 100.001m, "q-1"));
        var edge = await request.Service.PostService(_rig.Service(_rig.WaterService, 100m, "q-2"));

        over.Status.Should().BeFalse();
        over.Message.Should().Contain("100");
        edge.Status.Should().BeTrue(edge.Message + request.Errors);
        _rig.Transactions().Should().Be(1);
        (await request.Service.PostService(_rig.Service(_rig.WaterService, 0m, "q-3"))).Status.Should().BeFalse();
        (await request.Service.PostService(_rig.Service(_rig.WaterService, -1m, "q-4"))).Status.Should().BeFalse();
    }

    [Fact]
    public async Task DichVuMangMaGanDacBiet_GuiThang_BiChan_SERVICE_ROUTE()
    {
        var cancelFee = _rig.SeedService(_rig.RevenueType, "PHIHUY", "Phí huỷ", price: 50_000m, binding: "CANCEL_FEE");
        var request = _rig.Request(FolioRig.Owner);

        var response = await request.Service.PostService(_rig.Service(cancelFee, 1m, "route-1"));

        await _rig.AssertRejectedAsync(request, response, "SERVICE_ROUTE", 0);
    }

    [Fact]
    public async Task PhongDonDaCheckout_BiChan_ROOM_STATE_KhongGhi()
    {
        var checkedOut = _rig.SeedRoom(_rig.Reservation, status: 4);
        var request = _rig.Request(FolioRig.Owner);

        var response = await request.Service.PostService(_rig.Service(_rig.WaterService, 1m, "co-1", folioRoom: checkedOut));

        await _rig.AssertRejectedAsync(request, response, "ROOM_STATE", 0);
        response.Message.Should().Contain("Checked out");
    }

    [Fact]
    public async Task GiaKhacNiemYet_GhiDungGiaNhap_VaKhongChoSuaGiaKhiDichVuKhoaGia()
    {
        var editable = _rig.SeedService(_rig.RevenueType, "TUYCHINH", "Giá tuỳ chỉnh", price: 10_000m, editPrice: true);
        var request = _rig.Request(FolioRig.Owner);
        var changed = _rig.Service(editable, 1m, "p-1");
        changed.Price = 12_000m;
        var locked = _rig.Service(_rig.WaterService, 1m, "p-3");
        locked.Price = 1m;

        var ok = await request.Service.PostService(changed);
        var lockedResponse = await request.Service.PostService(locked);

        ok.Status.Should().BeTrue(ok.Message + request.Errors);
        lockedResponse.Status.Should().BeTrue(lockedResponse.Message);
        var rows = await request.RowsAsync();
        rows.Single(x => x.Id == ok.Data.TransactionIds.Single()).Price.Should().Be(12_000m);
        rows.Single(x => x.Id == lockedResponse.Data.TransactionIds.Single()).Price.Should().Be(20_000m, "dịch vụ không cho sửa giá ⇒ luôn giá niêm yết");
    }

    [Fact]
    public async Task BanTheoSanPham_GiaMonLuonLaGiaSanPham_DuDichVuChoSuaGia()
    {
        var service = _rig.SeedService(_rig.RevenueType, "BAR", "Quầy bar", billItems: true, editPrice: true);
        var beer = _rig.SeedProduct("P1", "Bia", 5_000m, service);
        var request = _rig.Request(FolioRig.Owner);

        var response = await request.Service.PostService(_rig.Service(service, 0, "s1", products: [new FolioProductLine { ProductId = beer, Quantity = 2m, Price = 1m }]));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var id = response.Data.TransactionIds.Single();
        (await request.RowsAsync()).Single(x => x.Id == id).Price.Should().Be(10_000m);
        request.Db.Set<App.Modules.PMS.Domain.TransactionItem>().Single(x => x.TransactionId == id).Price.Should().Be(5_000m, "giá gửi lên bị bỏ qua");
    }
}
