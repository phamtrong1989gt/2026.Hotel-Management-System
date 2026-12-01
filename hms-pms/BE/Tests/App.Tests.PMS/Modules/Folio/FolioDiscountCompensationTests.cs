using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀNH VI giảm giá toàn đơn và đền bù thẳng (K13; R-08-02-36…48): cơ sở giảm phần trăm CHỈ của bill đang chọn (kể cả khoản giảm âm đã ghi), cảnh báo mềm khi giảm vượt số còn nợ, hiệu lực theo NGÀY HỆ THỐNG, trần đền bù theo số dư DƯƠNG của bill, CF-29 kiểm TRONG giao dịch và lưu ERR-STATE.
/// Đột biến đã chạy: bỏ lọc trang của cơ sở · bỏ cảnh báo mềm · bỏ kiểm hiệu lực · bỏ trần đền bù · bỏ kiểm CF-29.
/// </summary>
public sealed class FolioDiscountCompensationTests : IDisposable
{
    private readonly FolioRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private PostFolioDiscountCommand Discount(int serviceId, string requestId, bool percent, decimal value, int page = 1) => new()
    {
        ReservationId = _rig.Reservation, ServiceId = serviceId, FolioReservationRoomId = _rig.Room, Page = page, IsPercent = percent,
        Amount = percent ? null : value, Percent = percent ? value : null, Reason = "Khách thân thiết", ExpectedDate = FolioRig.Today, RequestId = requestId,
    };

    private PostFolioCompensationCommand Compensation(decimal amount, string requestId) => new()
    {
        ReservationId = _rig.Reservation, UseReservationRoomId = _rig.Room, FolioReservationRoomId = _rig.Room, Page = 1, Amount = amount, Reason = "Làm vỡ ly",
        ExpectedDate = FolioRig.Today, RequestId = requestId,
    };

    private int DiscountService(bool net = true, string? validTo = null)
        => _rig.SeedService(_rig.RevenueType, (net ? "GGN" : "GGX") + (validTo ?? string.Empty), "Giảm giá " + (net ? "N" : "X") + validTo, tax: 10m, charge: 5m, net: net, discount: true, validTo: validTo);

    [Fact]
    public async Task GiamPhanTram_CoSoChiLaBillDangChon_KeCaKhoanGiamAm_TotalVaBaThanhPhanDeuAm()
    {
        var discount = DiscountService();
        var request = _rig.Request(FolioRig.Owner);
        await _rig.PostAsync(request, _rig.WaterService, 2m, "p1-a");            // 40,000 ở trang 1
        await _rig.PostAsync(request, _rig.WaterService, 1.5m, "p2-a", page: 2);  // 30,000 ở trang 2 — KHÔNG thuộc cơ sở

        var first = await request.Service.PostDiscount(Discount(discount, "d-1", percent: true, 10m));
        var second = await request.Service.PostDiscount(Discount(discount, "d-2", percent: true, 10m));

        first.Status.Should().BeTrue(first.Message + request.Errors);
        second.Status.Should().BeTrue(second.Message + request.Errors);
        var rows = await request.RowsAsync();
        var a = rows.Single(x => x.Id == first.Data.TransactionIds.Single());
        var b = rows.Single(x => x.Id == second.Data.TransactionIds.Single());
        a.Total.Should().Be(-4_000m);              // 10% của 40,000 (không cộng 30,000 của trang 2)
        b.Total.Should().Be(-3_600m);              // cơ sở nay 36,000 vì tính cả khoản giảm âm đã ghi
        (a.TotalFirstTax, a.TotalService, a.TotalTax).Should().Match<(decimal F, decimal S, decimal T)>(x => x.F < 0 && x.S < 0 && x.T < 0);
        a.Quantity.Should().Be(-1m);
        a.IsDiscountTrans.Should().BeTrue();
        a.ShiftId.Should().BeNull();
        a.Note.Should().Contain("Giảm 10%").And.Contain("Khách thân thiết");
    }

    [Fact]
    public async Task GiamVuotSoKhachConNo_VanGhi_KemCanhBaoMem()
    {
        var discount = DiscountService();
        var request = _rig.Request(FolioRig.Owner);
        await _rig.PostAsync(request, _rig.WaterService, 1m, "svc");   // nợ 20,000

        var response = await request.Service.PostDiscount(Discount(discount, "d-1", percent: false, 50_000m));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data.Warnings.Should().ContainSingle().Which.Should().Contain("vượt số khách còn nợ");
        response.Data.BillBalance.Should().Be(-30_000m);
    }

    [Fact]
    public async Task DichVuGiamGia_HetHieuLucTheoNgayHeThong_PhanTramChiChoIsNet_BiChan()
    {
        var expired = DiscountService(validTo: "2026-11-20");
        var notNet = DiscountService(net: false);
        var request = _rig.Request(FolioRig.Owner);
        await _rig.PostAsync(request, _rig.WaterService, 1m, "svc");

        var late = await request.Service.PostDiscount(Discount(expired, "d-1", percent: false, 1_000m));
        var percentOnGross = await request.Service.PostDiscount(Discount(notNet, "d-2", percent: true, 10m));
        var notDiscount = await request.Service.PostDiscount(Discount(_rig.WaterService, "d-3", percent: false, 1_000m));

        late.Data.ResultCode.Should().Be("DISCOUNT_SERVICE_INVALID");
        late.Message.Should().Contain("không còn hiệu lực");
        percentOnGross.Status.Should().BeFalse();
        percentOnGross.Message.Should().Contain("IsNET");
        notDiscount.Data.ResultCode.Should().Be("DISCOUNT_SERVICE_INVALID");
        _rig.Transactions().Should().Be(1);
    }

    [Fact]
    public async Task DenBu_VuotSoDuDuongCuaBill_COMPENSATION_CAP_VaGhiDuocKhiDuSoDu()
    {
        _rig.SeedService(_rig.RevenueType, "DENBU", "Đền bù", net: true, binding: "COMPENSATION");
        var request = _rig.Request(FolioRig.Owner);
        await _rig.PostAsync(request, _rig.WaterService, 2m, "svc");   // nợ 40,000

        var tooMuch = await request.Service.PostCompensation(Compensation(50_000m, "c-1"));
        await _rig.AssertRejectedAsync(request, tooMuch, "COMPENSATION_CAP", 1);
        tooMuch.Message.Should().Contain("40,000");
        var fits = await request.Service.PostCompensation(Compensation(30_000m, "c-2"));
        fits.Status.Should().BeTrue(fits.Message + request.Errors);
        var row = (await request.RowsAsync()).Single(x => x.BindingCode == "COMPENSATION");
        row.Total.Should().Be(-30_000m);
        row.Quantity.Should().Be(-1m);
        row.Price.Should().Be(30_000m);
        row.Note.Should().Be("Làm vỡ ly");
        row.UseReservationRoomId.Should().Be(_rig.Room);
        fits.Data.BillBalance.Should().Be(10_000m);
        var overAgain = await request.Service.PostCompensation(Compensation(10_001m, "c-3"));
        overAgain.Data.ResultCode.Should().Be("COMPENSATION_CAP");
    }

    [Fact]
    public async Task DenBu_Cf29Bat_ErrState_LuuTheoRequestId_GuiLaiVanLaCauCu()
    {
        _rig.SeedService(_rig.RevenueType, "DENBU", "Đền bù", net: true, binding: "COMPENSATION");
        var request = _rig.Request(FolioRig.Owner);
        await _rig.PostAsync(request, _rig.WaterService, 2m, "svc");
        _rig.Base.Execute("UPDATE \"Hotel\" SET CompensationRequiresComplaint = 1 WHERE Id = 1");

        var blocked = await request.Service.PostCompensation(Compensation(10_000m, "c-1"));
        _rig.Base.Execute("UPDATE \"Hotel\" SET CompensationRequiresComplaint = 0 WHERE Id = 1");
        var replay = await request.Service.PostCompensation(Compensation(10_000m, "c-1"));
        var fresh = await request.Service.PostCompensation(Compensation(10_000m, "c-2"));

        blocked.Status.Should().BeFalse();
        blocked.Data.ResultCode.Should().Be("ERR-STATE");
        replay.Status.Should().BeFalse("ERR-STATE đã lưu theo RequestId ⇒ phát lại đúng câu cũ");
        replay.Data.ResultCode.Should().Be("ERR-STATE");
        fresh.Status.Should().BeTrue(fresh.Message + request.Errors);
        _rig.Transactions().Should().Be(2);
    }
}
