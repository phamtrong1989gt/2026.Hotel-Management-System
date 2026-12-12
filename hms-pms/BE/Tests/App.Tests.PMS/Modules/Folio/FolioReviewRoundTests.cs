using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀNH VI các điểm sửa sau review độc lập ĐỢT 2 (#31, lessons #3 / #29): hộp chi tiết thấy đúng chiết khấu đã ghi, phần tử <c>null</c> trong danh sách của lệnh ⇒ từ chối (không lỗi 500),
/// khối Điều kiện trả phòng đọc HẾT bill của đơn, cổng ca <c>CA_CHO_DUYET</c> cho thanh toán thay / các bill, dấu <c>Expected*</c> của chuyển so TỪNG giao dịch.
/// Mỗi nhánh có ĐỘT BIẾN (bỏ kiểm ⇒ đỏ) — danh sách ở báo cáo của lượt.
/// </summary>
public sealed class FolioReviewRoundTests : IDisposable
{
    private readonly FolioRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task<int> PostDiscountedAsync(FolioRequest request, string requestId, decimal? rate, decimal? price)
    {
        var command = _rig.Service(_rig.WaterService, 2m, requestId, discountRate: rate);
        command.DiscountPrice = price;
        var response = await request.Service.PostService(command);
        response.Status.Should().BeTrue(response.Message + request.Errors);
        return response.Data.TransactionIds.Single();
    }

    // ── 1. Chiết khấu đã ghi (hộp Chi tiết giao dịch) ──

    [Fact]
    public async Task GetTransaction_TraChietKhauDaGhi_GiaoDichThanhToanTrong()
    {
        var request = _rig.Request(FolioRig.Owner);
        var byRate = await PostDiscountedAsync(request, "s1", 10m, null);
        var byPrice = await PostDiscountedAsync(request, "s2", null, 5_000m);
        var payment = (await request.Service.PostPayment(_rig.Payment(_rig.CardService, 10_000m, requestId: "p"))).Data.TransactionIds.Single();

        var rate = (await request.Service.GetTransaction(byRate)).Data;
        var price = (await request.Service.GetTransaction(byPrice)).Data;
        var pay = (await request.Service.GetTransaction(payment)).Data;

        (rate.DiscountRate, rate.DiscountPrice).Should().Be((10m, 0m));
        (price.DiscountRate, price.DiscountPrice).Should().Be((0m, 5_000m));
        (pay.DiscountRate, pay.DiscountPrice).Should().Be(((decimal?)null, (decimal?)null), "giao dịch thanh toán không có chiết khấu");
    }

    // ── 2. Phần tử null trong danh sách ──

    [Fact]
    public async Task PhanTuNullTrongDanhSach_ERR_INPUT_KhongLoi500()
    {
        var service = _rig.SeedService(_rig.RevenueType, "BAR", "Quầy bar", billItems: true);
        _rig.SeedProduct("P1", "Bia", 5_000m, service);
        var request = _rig.Request(FolioRig.Owner);
        var old = await _rig.PostAsync(request, _rig.WaterService, 2m, "s1");
        var rowsBefore = _rig.Transactions();

        var payAll = _rig.PayAll("pa-1", _rig.CardService, null);
        payAll.ExpectedBillBalances = [null!];
        var payAllResponse = await request.Service.PostPaymentAllBills(payAll);
        var post = await request.Service.PostService(_rig.Service(service, 0, "s-null", products: [null!]));
        var adjust = await request.Service.AdjustPartial(new AdjustFolioPartialCommand { ReservationId = _rig.Reservation, TransactionIds = [old], Mode = "products", Products = [null!], Reason = "Trả", ExpectedDate = FolioRig.Today, RequestId = "adj" });

        await _rig.AssertRejectedAsync(request, payAllResponse, "ERR-INPUT", rowsBefore);
        post.Status.Should().BeFalse();
        adjust.Status.Should().BeFalse();
        request.Errors.Should().BeEmpty("từ chối bằng thông điệp, không ném NullReference ở máy chủ (lỗi 500)");
    }

    // ── 3. Điều kiện trả phòng đọc hết bill ──

    [Fact]
    public async Task DieuKienTraPhong_BillCuaPhongNamSauTrangDauCuaDon_VanThay_MoreBillCountBang0()
    {
        for (var page = 1; page <= 110; page++)
            _rig.SeedTransaction(_rig.Reservation, null, _rig.WaterService, 1_000m, page: page);   // 110 bill sổ quỹ chung (đứng TRƯỚC bill của phòng khi sắp xếp)
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 5_000m, page: 2);
        var request = _rig.Request(FolioRig.Owner);

        var response = await request.Service.CheckoutCondition(new FolioCheckoutConditionQuery { ReservationId = _rig.Reservation, FolioKey = _rig.Room });

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data.Bills.Select(x => (x.Page, x.Balance)).Should().Equal([(2, 5_000m)], "bill của phòng nằm ở trang THỨ HAI của danh sách bill đơn — không được cắt lặng lẽ");
        response.Data.MoreBillCount.Should().Be(0);
    }

    [Fact]
    public async Task DieuKienTraPhong_DonQuaNhieuBill_VuotTranDocHet_BaoMoreBillCount()
    {
        for (var page = 1; page <= 1_005; page++)
            _rig.SeedTransaction(_rig.Reservation, null, _rig.WaterService, 1_000m, page: page);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 5_000m, page: 2);
        var request = _rig.Request(FolioRig.Owner);

        var response = await request.Service.CheckoutCondition(new FolioCheckoutConditionQuery { ReservationId = _rig.Reservation, FolioKey = _rig.Room });

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data.MoreBillCount.Should().Be(5, "1,005 bill (trang 100 là trang đã huỷ, không tính), đọc tối đa 10 trang × 100 = 1,000 ⇒ còn 5 bill chưa đọc, báo rõ thay vì cắt lặng lẽ");
        response.Data.Bills.Should().BeEmpty("bill của phòng nằm trong phần chưa đọc");
    }

    // ── 4. CA_CHO_DUYET ──

    private async Task<FolioRequest> PendingCloseShiftAsync(string? debtRequestId = "s1")
    {
        var shiftId = await _rig.Shift.OpenAsync(FolioRig.Owner, 1_000_000m);
        var request = _rig.Request(FolioRig.Owner);
        if (debtRequestId is not null)
            await _rig.PostAsync(request, _rig.WaterService, 2m, debtRequestId);   // bill nợ 40,000
        _rig.Base.Execute($"UPDATE \"Shift\" SET Status = 2 WHERE Id = {shiftId}");   // PendingClose
        return request;
    }

    [Fact]
    public async Task ThanhToanThay_CaChoDuyetDong_ChanTienMat_CA_CHO_DUYET_ChuyenKhoanVanGhi()
    {
        var request = await PendingCloseShiftAsync();
        var rowsBefore = _rig.Transactions();

        var cash = await request.Service.PostPaymentOnBehalf(_rig.OnBehalf(_rig.CashService, 10_000m, "ob-1"));
        await _rig.AssertRejectedAsync(request, cash, "CA_CHO_DUYET", rowsBefore);
        var card = await request.Service.PostPaymentOnBehalf(_rig.OnBehalf(_rig.CardService, 10_000m, "ob-2"));

        card.Status.Should().BeTrue(card.Message + request.Errors);
        (await request.RowsAsync()).Single(x => x.Nature == 1).ShiftId.Should().BeNull("ca chờ duyệt đóng không nhận giao dịch mới");
    }

    [Fact]
    public async Task ThanhToanCacBill_CaChoDuyetDong_ChanTienMat_CA_CHO_DUYET_ChuyenKhoanVanGhi()
    {
        var request = await PendingCloseShiftAsync();
        var rowsBefore = _rig.Transactions();

        var cash = await request.Service.PostPaymentAllBills(_rig.PayAll("pa-1", _rig.CashService, null, (_rig.Room, 1, 40_000m)));
        await _rig.AssertRejectedAsync(request, cash, "CA_CHO_DUYET", rowsBefore);
        var card = await request.Service.PostPaymentAllBills(_rig.PayAll("pa-2", _rig.CardService, null, (_rig.Room, 1, 40_000m)));

        card.Status.Should().BeTrue(card.Message + request.Errors);
        card.Data.BillBalance.Should().Be(0m);
    }

    // ── 5. Expected* của chuyển so TỪNG giao dịch ──

    [Fact]
    public async Task Chuyen_MotTrongHaiGiaoDichDaBiChuyenDiLucMoHop_ERR_STATE_KhongPhaiNOT_EFFECTIVE()
    {
        var request = _rig.Request(FolioRig.Owner);
        var first = await _rig.PostAsync(request, _rig.WaterService, 1m, "s1");
        var second = await _rig.PostAsync(request, _rig.WaterService, 1m, "s2");
        (await request.Service.MoveTransaction(_rig.Move("mv", "page", 2, null, second))).Status.Should().BeTrue();   // người khác chuyển giao dịch THỨ HAI sau khi hộp mở
        var rowsBefore = _rig.Transactions();

        var byPage = _rig.Move("a", "page", 3, null, first, second);
        byPage.ExpectedPage = 1;
        var pageResponse = await request.Service.MoveTransaction(byPage);
        var byFolio = _rig.Move("b", "folio", null, 0, first, second);
        byFolio.ExpectedFolioKey = _rig.Room;
        await request.Service.MoveTransaction(_rig.Move("mv2", "folio", null, 0, second));   // giao dịch thứ hai sang MAIN
        var folioResponse = await request.Service.MoveTransaction(byFolio);

        pageResponse.Data.ResultCode.Should().Be("ERR-STATE", pageResponse.Message);
        folioResponse.Data.ResultCode.Should().Be("ERR-STATE", folioResponse.Message);
        _rig.Transactions().Should().Be(rowsBefore);
        (await request.RowsAsync()).Single(x => x.Id == first).Page.Should().Be(1, "không ghi gì");
    }
}
