using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀNH VI các điểm sửa sau review độc lập ĐỢT 2 (#31, lessons #3 / #29): chiết khấu của «Huỷ và ghi lại» không được lặng lẽ mất, phần tử <c>null</c> trong danh sách của lệnh ⇒ từ chối (không lỗi 500),
/// khối Điều kiện trả phòng đọc HẾT bill của đơn, cổng ca <c>CA_CHO_DUYET</c> cho thanh toán thay / các bill / huỷ và ghi lại, dấu <c>Expected*</c> của chuyển so TỪNG giao dịch.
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

    // ── 1. Chiết khấu của Huỷ và ghi lại ──

    [Fact]
    public async Task Thay_GiaoDichCoChietKhau_GuiDuHaiTruong_GiuChietKhau_KhongCoDongChietKhauTrongNhatKy()
    {
        var request = _rig.Request(FolioRig.Owner);
        var old = await PostDiscountedAsync(request, "s1", 10m, null);   // 40,000 − 10% = 36,000

        var command = _rig.ReplaceService(old, "r-1", _rig.WaterService, quantity: 3m);
        command.DiscountRate = 10m;
        command.DiscountPrice = 0m;
        var response = await request.Service.ReplaceTransaction(command);

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var created = (await request.RowsAsync()).Single(x => x.Id == response.Data.ReplacementId);
        (created.Total, created.TotalDiscount, created.DiscountRate).Should().Be((54_000m, 6_000m, (decimal?)10m), "60,000 − 10% — chiết khấu giữ nguyên");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Chiết khấu:%'").Should().Be(0, "chiết khấu không đổi ⇒ không có dòng thay đổi chiết khấu");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Số lượng: 2 sang 3%'").Should().Be(1);
    }

    [Fact]
    public async Task Thay_GiaoDichCoChietKhau_ThieuCaHaiTruong_ERR_INPUT_KhongGhiGi_KhongLuuRequestId()
    {
        var request = _rig.Request(FolioRig.Owner);
        var byRate = await PostDiscountedAsync(request, "s1", 10m, null);
        var byPrice = await PostDiscountedAsync(request, "s2", null, 5_000m);
        var rowsBefore = _rig.Transactions();
        var requestsBefore = _rig.Requests();

        var missingRate = await request.Service.ReplaceTransaction(_rig.ReplaceService(byRate, "r-1", _rig.WaterService, quantity: 3m));
        var missingPrice = await request.Service.ReplaceTransaction(_rig.ReplaceService(byPrice, "r-2", _rig.WaterService, quantity: 3m));

        await _rig.AssertRejectedAsync(request, missingRate, "ERR-INPUT", rowsBefore);
        await _rig.AssertRejectedAsync(request, missingPrice, "ERR-INPUT", rowsBefore);
        missingRate.Message.Should().Contain("chiết khấu");
        _rig.Requests().Should().Be(requestsBefore, "từ chối KHÔNG lưu theo RequestId");
        (await request.RowsAsync()).Where(x => x.Id == byRate || x.Id == byPrice).Should().OnlyContain(x => x.Page == 1, "hai giao dịch cũ còn nguyên");
    }

    [Fact]
    public async Task Thay_GiaoDichKhongChietKhau_KhongGuiChietKhau_VanDuocPhep()
    {
        var request = _rig.Request(FolioRig.Owner);
        var old = await _rig.PostAsync(request, _rig.WaterService, 2m, "s1");

        var response = await request.Service.ReplaceTransaction(_rig.ReplaceService(old, "r-1", _rig.WaterService, quantity: 3m));

        response.Status.Should().BeTrue(response.Message + request.Errors, "giao dịch cũ không có chiết khấu ⇒ không đòi gửi");
    }

    [Fact]
    public async Task Thay_GiaoDichCoChietKhau_DoiPhanTram_Va_BoChietKhauBangHaiSo0_TinhDungVaGhiNhatKy()
    {
        var request = _rig.Request(FolioRig.Owner);
        var old = await PostDiscountedAsync(request, "s1", 10m, null);

        var changeRate = _rig.ReplaceService(old, "r-1", _rig.WaterService, quantity: 3m);
        changeRate.DiscountRate = 20m;
        changeRate.DiscountPrice = 0m;
        var first = await request.Service.ReplaceTransaction(changeRate);
        first.Status.Should().BeTrue(first.Message + request.Errors);
        var createdRate = (await request.RowsAsync()).Single(x => x.Id == first.Data.ReplacementId);

        var removeCommand = _rig.ReplaceService(first.Data.ReplacementId!.Value, "r-2", _rig.WaterService, quantity: 3m);
        removeCommand.ExpectedUpdated = new FolioExpectedState { Page = 1, FolioReservationRoomId = _rig.Room, ReferentId = old, ReferentType = 3 };
        removeCommand.DiscountRate = 0m;
        removeCommand.DiscountPrice = 0m;
        var second = await request.Service.ReplaceTransaction(removeCommand);

        (createdRate.Total, createdRate.TotalDiscount).Should().Be((48_000m, 12_000m), "60,000 − 20%");
        second.Status.Should().BeTrue(second.Message + request.Errors);
        (await request.RowsAsync()).Single(x => x.Id == second.Data.ReplacementId).Total.Should().Be(60_000m, "bỏ chiết khấu CÓ CHỦ Ý (gửi 0) thì được");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Chiết khấu:%'").Should().Be(2, "đổi 10→20 và 20→0 đều có dòng thay đổi");
    }

    [Fact]
    public async Task Thay_GiaoDichChietKhauTheoSoTien_GuiDu_GiuNguyen_VaDoiSoLuongTinhDung()
    {
        var request = _rig.Request(FolioRig.Owner);
        var old = await PostDiscountedAsync(request, "s1", null, 5_000m);   // 40,000 − 5,000 = 35,000

        var command = _rig.ReplaceService(old, "r-1", _rig.WaterService, quantity: 3m);
        command.DiscountRate = 0m;
        command.DiscountPrice = 5_000m;
        var response = await request.Service.ReplaceTransaction(command);

        response.Status.Should().BeTrue(response.Message + request.Errors);
        (await request.RowsAsync()).Single(x => x.Id == response.Data.ReplacementId).Total.Should().Be(55_000m, "60,000 − 5,000");
    }

    [Fact]
    public async Task GetTransaction_TraChietKhauCu_ChoHopHuyVaGhiLai_GiaoDichThanhToanTrong()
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
        var replace = _rig.ReplaceService(old, "r-1", service);
        replace.Products = [null!];
        var replaceResponse = await request.Service.ReplaceTransaction(replace);
        var post = await request.Service.PostService(_rig.Service(service, 0, "s-null", products: [null!]));
        var adjust = await request.Service.AdjustPartial(new AdjustFolioPartialCommand { ReservationId = _rig.Reservation, TransactionIds = [old], Mode = "products", Products = [null!], Reason = "Trả", ExpectedDate = FolioRig.Today, RequestId = "adj" });

        await _rig.AssertRejectedAsync(request, payAllResponse, "ERR-INPUT", rowsBefore);
        await _rig.AssertRejectedAsync(request, replaceResponse, "ERR-INPUT", rowsBefore);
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

    [Fact]
    public async Task HuyVaGhiLai_CaChoDuyetDong_GiaoDichCuLaTienMat_CA_CHO_DUYET_CuKhongTienMatThiVanThay()
    {
        var shiftId = await _rig.Shift.OpenAsync(FolioRig.Owner, 1_000_000m);
        var request = _rig.Request(FolioRig.Owner);
        var cashOld = (await request.Service.PostPayment(_rig.Payment(_rig.CashService, 100_000m, requestId: "p-1"))).Data.TransactionIds.Single();
        var cardOld = (await request.Service.PostPayment(_rig.Payment(_rig.CardService, 100_000m, requestId: "p-2"))).Data.TransactionIds.Single();
        _rig.Base.Execute($"UPDATE \"Shift\" SET Status = 2 WHERE Id = {shiftId}");   // PendingClose
        var rowsBefore = _rig.Transactions();

        var cashReplace = await request.Service.ReplaceTransaction(_rig.ReplacePayment(cashOld, "r-1", _rig.CashService, 80_000m));

        await _rig.AssertRejectedAsync(request, cashReplace, "CA_CHO_DUYET", rowsBefore);
        var cardReplace = await request.Service.ReplaceTransaction(_rig.ReplacePayment(cardOld, "r-2", _rig.CardService, 80_000m));
        cardReplace.Status.Should().BeTrue(cardReplace.Message + request.Errors, "tiền không phải tiền mặt ⇒ không bắt buộc ca");
        (await request.RowsAsync()).Single(x => x.Id == cashOld).Page.Should().Be(1, "giao dịch tiền mặt cũ còn nguyên");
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
