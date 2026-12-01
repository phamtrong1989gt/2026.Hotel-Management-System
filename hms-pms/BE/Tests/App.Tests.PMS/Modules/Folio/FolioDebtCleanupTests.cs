using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀNH VI dọn nợ đợt 1 (A-111 mục 6): (a) số lượng CÒN LẠI theo giao dịch và theo sản phẩm cho hộp điều chỉnh; (b) số bill có thông tin khách; (c) mã giao dịch vướng khi huỷ (G4); cộng bảng bill có lọc dấu / Folio chưa đóng sổ / cờ đặt cọc / Folio đóng sổ cho hộp thanh toán các bill còn dư.
/// Mỗi nhánh có ĐỘT BIẾN (đổi phép tính ⇒ đỏ) — danh sách ở báo cáo của lượt.
/// </summary>
public sealed class FolioDebtCleanupTests : IDisposable
{
    private readonly FolioRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task<int> AdjustQuantityAsync(FolioRequest request, int root, decimal quantity, string requestId)
    {
        var response = await request.Service.AdjustPartial(new AdjustFolioPartialCommand { ReservationId = _rig.Reservation, TransactionIds = [root], Mode = "quantity", Quantity = quantity, Reason = "Trả", ExpectedDate = FolioRig.Today, RequestId = requestId });
        response.Status.Should().BeTrue(response.Message + request.Errors);
        return response.Data.TransactionIds.Single();
    }

    [Fact]
    public async Task GetTransaction_SoLuongConLaiTheoGiaoDich_GocTruCacDongDieuChinhHieuLuc_DongKhacKhongCo()
    {
        var request = _rig.Request(FolioRig.Owner);
        var root = await _rig.PostAsync(request, _rig.WaterService, 5m, "s1");
        var first = await AdjustQuantityAsync(request, root, 2m, "a1");
        var second = await AdjustQuantityAsync(request, root, 1m, "a2");

        var detail = (await request.Service.GetTransaction(root)).Data;
        var line = (await request.Service.GetTransaction(first)).Data;
        (await request.Service.CancelTransaction(_rig.Cancel("c", "Dòng điều chỉnh nhầm", second))).Status.Should().BeTrue();   // huỷ dòng điều chỉnh thứ hai ⇒ số lượng được trả lại
        var afterCancelLine = (await request.Service.GetTransaction(root)).Data;

        (detail.RemainingQuantity, detail.RemainingTotal).Should().Be((2m, 40_000m), "5 − 2 − 1 = 2; 100,000 − 40,000 − 20,000");
        (line.RemainingQuantity, line.RemainingTotal).Should().Be((null, null), "dòng điều chỉnh không phải gốc");
        afterCancelLine.RemainingQuantity.Should().Be(3m, "dòng điều chỉnh đã huỷ (trang 100) không còn trừ số lượng");
    }

    [Fact]
    public async Task GetTransaction_SoLuongConLaiTheoSanPham_CongDonDongDieuChinhCungSanPham_GocBanSanPhamMoiCo()
    {
        var service = _rig.SeedService(_rig.RevenueType, "BAR", "Quầy bar", billItems: true);
        var beer = _rig.SeedProduct("P1", "Bia", 5_000m, service);
        var nuts = _rig.SeedProduct("P2", "Lạc", 3_000m, service);
        var request = _rig.Request(FolioRig.Owner);
        var root = (await request.Service.PostService(_rig.Service(service, 0, "s1", products: [new FolioProductLine { ProductId = beer, Quantity = 4m }, new FolioProductLine { ProductId = nuts, Quantity = 2m }]))).Data.TransactionIds.Single();
        var adjusted = await request.Service.AdjustPartial(new AdjustFolioPartialCommand
        {
            ReservationId = _rig.Reservation, TransactionIds = [root], Mode = "products", Products = [new FolioProductLine { ProductId = beer, Quantity = 1m }], Reason = "Trả bia", ExpectedDate = FolioRig.Today, RequestId = "a1",
        });
        adjusted.Status.Should().BeTrue(adjusted.Message + request.Errors);

        var detail = (await request.Service.GetTransaction(root)).Data;
        var line = (await request.Service.GetTransaction(adjusted.Data.TransactionIds.Single())).Data;

        detail.Items.Select(x => (x.ProductId, x.RemainingQuantity)).Should().BeEquivalentTo([(beer, (decimal?)3m), (nuts, (decimal?)2m)]);
        line.Items.Should().OnlyContain(x => x.RemainingQuantity == null, "dòng điều chỉnh / đối trừ không mang số còn lại");
    }

    [Fact]
    public async Task GetFolio_SoBillCoThongTinKhach_DemTheoBill_SauXoaVeKhong()
    {
        var request = _rig.Request(FolioRig.Owner);
        await _rig.PostAsync(request, _rig.WaterService, 1m, "s1");
        var none = (await request.Service.GetFolio(new FolioOverviewQuery { ReservationId = _rig.Reservation })).Data.BillsWithInfoCount;
        (await request.Service.SavePageInfo(new SaveFolioPageInfoCommand { ReservationId = _rig.Reservation, FolioReservationRoomId = _rig.Room, Page = 1, ReceiverName = "A", RequestId = "p1" })).Status.Should().BeTrue();
        (await request.Service.SavePageInfo(new SaveFolioPageInfoCommand { ReservationId = _rig.Reservation, FolioReservationRoomId = _rig.Room, Page = 2, ReceiverName = "B", RequestId = "p2" })).Status.Should().BeTrue();
        (await request.Service.SavePageInfo(new SaveFolioPageInfoCommand { ReservationId = _rig.Reservation, FolioReservationRoomId = null, Page = 1, ReceiverName = "C", RequestId = "p3" })).Status.Should().BeTrue();
        var three = (await request.Service.GetFolio(new FolioOverviewQuery { ReservationId = _rig.Reservation })).Data.BillsWithInfoCount;
        (await request.Service.ClearPageInfo(new ClearFolioPageInfoCommand { ReservationId = _rig.Reservation, Reason = "Hết hạn" })).Status.Should().BeTrue();
        var cleared = (await request.Service.GetFolio(new FolioOverviewQuery { ReservationId = _rig.Reservation })).Data.BillsWithInfoCount;

        (none, three, cleared).Should().Be((0, 3, 0));
    }

    [Fact]
    public async Task Huy_MotGiaoDichVuong_TraDungMaVuong_KhongLietKeGiaoDichHopLe()
    {
        var request = _rig.Request(FolioRig.Owner);
        var good = await _rig.PostAsync(request, _rig.WaterService, 1m, "s1");
        var yesterday = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 5_000m, dateSystem: "2026-11-20 00:00:00");
        var alsoBad = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 6_000m, dateSystem: "2026-11-19 00:00:00");
        var rowsBefore = _rig.Transactions();

        var response = await request.Service.CancelTransaction(_rig.Cancel("c-1", "Sai", good, yesterday, alsoBad));

        await _rig.AssertRejectedAsync(request, response, "DAY_CLOSED", rowsBefore);
        response.Data.BlockedIds.Should().Equal([yesterday, alsoBad], "G4: đúng các giao dịch vướng, tăng dần; giao dịch hợp lệ không bị đánh dấu");
    }

    [Fact]
    public async Task SearchBills_LocDauSoDu_FolioChuaDongSo_CoDatCoc_TrangHuyKhongVaoBoLocDau()
    {
        var closedRoom = _rig.SeedRoom(_rig.Reservation, status: 4);
        var request = _rig.Request(FolioRig.Owner);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 40_000m);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CardService, -90_000m, page: 2, nature: 1, paymentKind: 1);
        _rig.SeedTransaction(_rig.Reservation, closedRoom, _rig.WaterService, 9_000m);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 1_000m, page: 100);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 0m, page: 3);

        var all = (await request.Service.SearchBills(new FolioBillSearchCommand { ReservationId = _rig.Reservation })).Data;
        var open = (await request.Service.SearchBills(new FolioBillSearchCommand { ReservationId = _rig.Reservation, OnlyOpenFolios = true, BalanceSign = "NonZero" })).Data;
        var positive = (await request.Service.SearchBills(new FolioBillSearchCommand { ReservationId = _rig.Reservation, BalanceSign = "Positive" })).Data;
        var negative = (await request.Service.SearchBills(new FolioBillSearchCommand { ReservationId = _rig.Reservation, BalanceSign = "negative" })).Data;

        all.Single(x => x.FolioReservationRoomId == closedRoom).IsFolioClosed.Should().BeTrue();
        all.Where(x => x.FolioReservationRoomId == _rig.Room).Should().OnlyContain(x => !x.IsFolioClosed);
        all.Single(x => x.Page == 2).HasDeposit.Should().BeTrue();
        all.Single(x => x.Page == 1 && x.FolioReservationRoomId == _rig.Room).HasDeposit.Should().BeFalse();
        open.Select(x => (x.FolioReservationRoomId, x.Page, x.Balance)).Should().Equal([(_rig.Room, 1, 40_000m), (_rig.Room, 2, -90_000m)], "bỏ Folio đã đóng sổ, bill bằng 0 và trang 100");
        positive.Select(x => x.Balance).Should().Equal([40_000m, 9_000m]);
        negative.Select(x => x.Balance).Should().Equal([-90_000m]);
    }

    [Fact]
    public async Task GetTransaction_LyDoKhongHuyVaGhiLaiDuoc_ChiMoiKhiGiaoDichDuDieuKien()
    {
        var request = _rig.Request(FolioRig.Owner);
        var good = await _rig.PostAsync(request, _rig.WaterService, 3m, "s1");
        var withAdjustment = await _rig.PostAsync(request, _rig.WaterService, 3m, "s2");
        await AdjustQuantityAsync(request, withAdjustment, 1m, "a1");
        var discount = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, -5_000m, isDiscount: true);

        var eligible = (await request.Service.GetTransaction(good)).Data;
        var adjusted = (await request.Service.GetTransaction(withAdjustment)).Data;
        var discounted = (await request.Service.GetTransaction(discount)).Data;

        eligible.ReplaceBlockCode.Should().BeNull();
        eligible.ReplaceBlockMessage.Should().BeNull();
        adjusted.ReplaceBlockCode.Should().Be("HAS_ADJUSTMENT");
        discounted.ReplaceBlockCode.Should().Be("REPLACE_NOT_ALLOWED");
        discounted.ReplaceBlockMessage.Should().Contain("Giảm giá toàn đơn");
    }
}
