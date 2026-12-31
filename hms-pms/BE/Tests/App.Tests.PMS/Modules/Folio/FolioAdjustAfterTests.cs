using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀNH VI F-08-08 Điều chỉnh sau Check-out / sau đóng ngày (ĐỢT 3, A-136 mục 2; bài học #29): điều kiện mở, dòng điều chỉnh có gốc ghi MỚI vào sổ quỹ chung (PostMode 1, ngày hiện tại, gốc KHÔNG đổi) + dòng cân đưa bill về ĐÚNG 0,
/// bill khác 0 ⇒ không ghi gì, vượt phần còn lại, gốc ngoài tập, Receivable đã phân bổ bị chặn (#32), đảo dấu hai lần ⇒ ERR-STATE, dòng bổ sung ROOM_DAY / cấm đền bù, bill điều chỉnh không trống, trần CF-10, IDOR, ERR-DUP.
/// </summary>
public sealed class FolioAdjustAfterTests : IDisposable
{
    private const string Yesterday = "2026-11-20 00:00:00";
    private readonly FolioRig _rig = new();
    private readonly int _refund;
    private readonly FakeAllocationCheck _allocation = new();

    public FolioAdjustAfterTests()
    {
        _rig.SetHotel();
        _refund = _rig.SeedPaymentService("HT", 2);
    }

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private FolioRequest Request() => _rig.Request(allocationCheck: _allocation);

    private AdjustFolioAfterCloseCommand Cmd(string? requestId, bool preview, FolioAdjustLine[] lines, params FolioAdjustBalanceLine[] balances) => new()
    {
        Preview = preview, ReservationId = _rig.Reservation, ExpectedDate = FolioRig.Today, RequestId = requestId, Reason = "Khách phản ánh giá",
        Lines = [.. lines], Balances = [.. balances],
    };

    private static FolioAdjustLine EditAmount(int root, decimal amount) => new() { Kind = "edit", RootId = root, Mode = "amount", Amount = amount };

    private FolioAdjustBalanceLine Refund(decimal amount, int page = 1) => new() { Kind = 2, ServiceId = _refund, Amount = amount, Page = page };

    private FolioAdjustBalanceLine Pay(decimal amount, int page = 1) => new() { Kind = 0, ServiceId = _rig.CardService, Amount = amount, Page = page };

    /// <summary>Phòng-đơn chính đã Check-out (Folio đóng sổ) + giao dịch nước 100 000 ngày hôm qua ở Folio phòng.</summary>
    private int ClosedRoot()
    {
        _rig.SetStatus(_rig.Room, (int)EReservationRoomStatus.Checkout);
        return _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 100_000m, useRoom: _rig.Room, dateSystem: Yesterday);
    }

    /// <summary>
    /// Khách đã trả THẬT: thanh toán thẻ ở bill phòng ngày hôm qua (tiền nằm ở Folio phòng, trong khi dòng điều chỉnh và dòng cân ghi vào sổ quỹ chung — R-08-08-2). Từ A-232 dòng cân Hoàn tiền chỉ ghi được khi cả đơn
    /// có tiền thật đã thu ròng đủ số hoàn (R-08-08-16); các test hoàn tiền dưới đây cần khoản này, nếu không bị chặn <c>REFUND_CAP</c>.
    /// </summary>
    private int PayRoom(decimal amount) => _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CardService, -amount, nature: 1, paymentKind: 0, dateSystem: Yesterday);

    [Fact]
    public async Task KhongThoaDieuKienMo_ChanVaKhongGhi()
    {
        var preview = await Request().Service.Adjust(Cmd(null, true, []));
        preview.Data.Eligible.Should().BeFalse();
        preview.Data.NotEligibleMessage.Should().StartWith(FolioRules.MsgAdjustNotEligible);

        var root = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 100_000m, useRoom: _rig.Room);
        var write = await Request().Service.Adjust(Cmd("adj-0", false, [EditAmount(root, 10_000m)], Refund(10_000m)));
        write.Data.ResultCode.Should().Be(FolioRules.CodeNotEligible);
        _rig.Transactions().Should().Be(1);
    }

    [Fact]
    public async Task DieuChinhSoTien_XemTruoc_GoiYHoanTien_Ghi_BillVeKhong_GocKhongDoi()
    {
        var root = ClosedRoot();
        PayRoom(100_000m);
        var preview = await Request().Service.Adjust(Cmd(null, true, [EditAmount(root, 30_000m)]));
        preview.Status.Should().BeTrue(preview.Message);
        preview.Data.DefaultPage.Should().Be(1);
        preview.Data.Lines.Single().Total.Should().Be(-30_000m);
        var bill = preview.Data.Bills.Single();
        (bill.Page, bill.Sum, bill.SuggestedKind, bill.SuggestedAmount).Should().Be((1, -30_000m, (byte?)2, 30_000m), "S < 0 ⇒ dòng cân Refund |S| (R-08-08-16)");

        var request = Request();
        var r = await request.Service.Adjust(Cmd("adj-1", false, [EditAmount(root, 30_000m)], Refund(30_000m)));

        r.Status.Should().BeTrue(r.Message + request.Errors);
        r.Data.TransactionIds.Should().HaveCount(2);
        var rows = await request.RowsAsync();
        var adj = rows.Single(x => x.ReferentId == root);
        (adj.FolioReservationRoomId, adj.Page, adj.PostMode, adj.ReferentType, adj.DateSystem, adj.Total, adj.UseReservationRoomId)
            .Should().Be(((int?)null, 1, (byte?)1, (byte?)2, FolioRig.Today, -30_000m, (int?)_rig.Room), "dòng MỚI ở sổ quỹ chung, PostMode 1, ngày HIỆN TẠI, kế thừa phòng phát sinh (R-08-08-2, 5)");
        rows.Where(x => x.FolioReservationRoomId == null && x.Page == 1).Sum(x => x.Total).Should().Be(0, "bill bị chạm về ĐÚNG 0");
        var original = rows.Single(x => x.Id == root);
        (original.Total, original.Page, original.ReferentType).Should().Be((100_000m, 1, (byte?)null), "sổ cái chỉ ghi thêm: gốc KHÔNG đổi");
        _rig.Base.Rows("SELECT Action FROM \"Log\"").Should().Contain(x => x.StartsWith("AdjustTransaction"));
    }

    [Fact]
    public async Task BillKhongVeKhong_HuyToanBo_KhongGhiGi()
    {
        var root = ClosedRoot();
        var r = await Request().Service.Adjust(Cmd("adj-2", false, [EditAmount(root, 30_000m)], Refund(20_000m)));

        r.Status.Should().BeFalse();
        r.Data.ResultCode.Should().Be(FolioRules.CodeBillNotZero);
        _rig.Transactions().Should().Be(1);
    }

    [Fact]
    public async Task VuotPhanConLai_VaSoLuongVuot_BiChan()
    {
        var root = ClosedRoot();
        PayRoom(100_000m);
        (await Request().Service.Adjust(Cmd("adj-3", false, [EditAmount(root, 150_000m)], Refund(150_000m)))).Data.ResultCode.Should().Be(FolioRules.CodeAmountExceeds);
        (await Request().Service.Adjust(Cmd("adj-4", false, [new FolioAdjustLine { Kind = "edit", RootId = root, Mode = "quantity", Quantity = 2 }], Refund(200_000m))))
            .Data.ResultCode.Should().Be(FolioRules.CodeQtyExceeds);
        (await Request().Service.Adjust(Cmd("adj-4b", false, [new FolioAdjustLine { Kind = "edit", RootId = root, Mode = "percent", Percent = 100 }], Refund(100_000m))))
            .Status.Should().BeTrue("100% = hết phần còn lại");
        (await Request().Service.Adjust(Cmd("adj-4c", false, [EditAmount(root, 1m)], Refund(1m))))
            .Data.ResultCode.Should().Be(FolioRules.CodeAmountExceeds, "phần còn lại = 0 sau lần giảm hết (đếm dòng điều chỉnh còn hiệu lực)");
    }

    [Fact]
    public async Task GocNgoaiTap_FolioMoNgayHienTai_VaDenBu_BiChan()
    {
        var open = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 100_000m, useRoom: _rig.Room);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CardService, -10_000m, nature: 1, paymentKind: 0, dateSystem: Yesterday);   // thanh toán ngày đã đóng ⇒ đơn thoả điều kiện mở
        var openResult = await Request().Service.Adjust(Cmd("adj-5", false, [EditAmount(open, 10_000m)], Refund(10_000m)));
        openResult.Data.ResultCode.Should().Be(FolioRules.CodeRootNotAllowed, "Folio chưa đóng sổ + ngày hiện tại ⇒ dùng Điều chỉnh một phần (R-08-08-5)");

        var comp = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, -50_000m, bindingCode: FolioRules.BindingCompensation, dateSystem: Yesterday);
        (await Request().Service.Adjust(Cmd("adj-6", false, [EditAmount(comp, 10_000m)], Refund(10_000m)))).Data.ResultCode.Should().Be(FolioRules.CodeRootNotAllowed);
    }

    [Fact]
    public async Task DaoDauReceivableDaPhanBo_BiChan_GoiKiemPhanBo32()
    {
        _rig.SetStatus(_rig.Room, (int)EReservationRoomStatus.Checkout);
        var receivable = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CardService, -50_000m, nature: 1, paymentKind: 3, dateSystem: Yesterday);
        _allocation.Allocated.Add(receivable);

        var r = await Request().Service.Adjust(Cmd("adj-7", false, [new FolioAdjustLine { Kind = "reverse", RootId = receivable }], Pay(50_000m)));

        r.Data.ResultCode.Should().Be(PartnerReceiptRules.CodeReceivableAllocated);
        _allocation.Calls.Should().BeGreaterThan(0);
        _rig.Transactions().Should().Be(1);
    }

    [Fact]
    public async Task DaoDauThanhToan_LanHai_ErrState_LuuTheoRequestId_KhongChepPaymentRef()
    {
        var payment = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CardService, -50_000m, nature: 1, paymentKind: 0, dateSystem: Yesterday);
        _rig.Base.Execute($"UPDATE \"Transaction\" SET PaymentRef = 'REF-1' WHERE Id = {payment}");
        var request = Request();

        var first = await request.Service.Adjust(Cmd("adj-8", false, [new FolioAdjustLine { Kind = "reverse", RootId = payment }], Pay(50_000m)));
        first.Status.Should().BeTrue(first.Message + request.Errors);
        var counter = (await request.RowsAsync()).Single(x => x.ReferentId == payment);
        (counter.Total, counter.ReferentType, counter.PaymentRef, counter.PostMode).Should().Be((50_000m, (byte?)2, (string?)null, (byte?)1), "đối ứng = số đối của gốc, PaymentRef trống (OQ-M08-054)");

        var requestsBefore = _rig.Requests();
        var second = await Request().Service.Adjust(Cmd("adj-9", false, [new FolioAdjustLine { Kind = "reverse", RootId = payment }], Pay(50_000m)));
        second.Data.ResultCode.Should().Be("ERR-STATE");
        second.Message.Should().Be(FolioRules.MsgAlreadyReversed);
        _rig.Requests().Should().Be(requestsBefore + 1, "ERR-STATE lưu theo RequestId (R-08-08-13)");
    }

    [Fact]
    public async Task DongBoSung_RoomDay_PostMode1_VaCamDenBu()
    {
        _rig.SetStatus(_rig.Room, (int)EReservationRoomStatus.Checkout);
        var roomDay = _rig.SeedBound(FolioRules.BindingRoomDay);
        var request = Request();

        var r = await request.Service.Adjust(Cmd("adj-10", false, [new FolioAdjustLine { Kind = "add", ServiceId = roomDay, Price = 200_000m, Quantity = 1, UseReservationRoomId = _rig.Room }], Pay(200_000m)));

        r.Status.Should().BeTrue(r.Message + request.Errors);
        var add = (await request.RowsAsync()).Single(x => x.ServiceId == roomDay);
        (add.BindingCode, add.PostMode, add.FolioReservationRoomId, add.Total).Should().Be((FolioRules.BindingRoomDay, (byte?)1, (int?)null, 200_000m), "dòng bổ sung ROOM_DAY ngày hiện tại, KHÔNG chiếm ô (R-08-08-11)");

        var comp = _rig.SeedBound(FolioRules.BindingCompensation);
        (await Request().Service.Adjust(Cmd("adj-11", false, [new FolioAdjustLine { Kind = "add", ServiceId = comp, Quantity = 1, Price = 1_000m }], Refund(1_000m, 2))))
            .Data.ResultCode.Should().Be(FolioRules.CodeServiceNotAllowed);
    }

    [Fact]
    public async Task BillDieuChinhKhongTrong_BiChan_MacDinhChonBillSoDu0()
    {
        var root = ClosedRoot();
        _rig.SeedTransaction(_rig.Reservation, null, _rig.WaterService, 10_000m);   // MAIN trang 1 đang dư 10 000

        var preview = await Request().Service.Adjust(Cmd(null, true, []));
        preview.Data.DefaultPage.Should().Be(2, "bill mặc định = trang nhỏ nhất của MAIN có số dư 0 (R-08-08-15)");

        var cmd = Cmd("adj-12", false, [EditAmount(root, 10_000m)], Refund(10_000m));
        cmd.Page = 1;
        var r = await Request().Service.Adjust(cmd);
        r.Data.ResultCode.Should().Be(FolioRules.CodeBillNotEmpty);
        r.Message.Should().Contain("đang còn nợ 10.000, hãy chọn bill đã cân", "số dư trong câu báo nói bằng chữ (dev 2026-12-31)");
    }

    [Fact]
    public async Task TheoSanPham_DongDieuChinhAm_DongKhoAmQuaK59_VuotSoConLaiBiChan()
    {
        _rig.SetStatus(_rig.Room, (int)EReservationRoomStatus.Checkout);
        var minibar = _rig.SeedService(_rig.RevenueType, "MB", "Minibar", billItems: true);
        var coca = _rig.SeedProduct("COCA", "Coca", 10_000m, minibar);
        var root = _rig.SeedTransaction(_rig.Reservation, _rig.Room, minibar, 30_000m, useRoom: _rig.Room, dateSystem: Yesterday);
        PayRoom(30_000m);
        _rig.Base.Execute($"UPDATE \"Transaction\" SET BillType = 1, Price = 30000 WHERE Id = {root}");
        _rig.Base.SeedRaw("TransactionItem", ("HotelId", 1), ("TransactionId", root), ("ProductId", coca), ("ProductName", "Coca"), ("Quantity", "3.0"), ("Price", "10000.0"), ("Total", "30000.0"), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var sink = new RecordingFolioStockSink();
        var line = new FolioAdjustLine { Kind = "edit", RootId = root, Mode = "products", Products = [new FolioProductLine { ProductId = coca, Quantity = 2 }] };

        var over = await _rig.Request(stockSink: sink).Service.Adjust(Cmd("adj-p0", false, [new FolioAdjustLine { Kind = "edit", RootId = root, Mode = "products", Products = [new FolioProductLine { ProductId = coca, Quantity = 4 }] }], Refund(40_000m)));
        over.Data.ResultCode.Should().Be(FolioRules.CodeQtyExceeds);

        var r = await _rig.Request(stockSink: sink).Service.Adjust(Cmd("adj-p1", false, [line], Refund(20_000m)));

        r.Status.Should().BeTrue(r.Message);
        var adj = (await _rig.Request().RowsAsync()).Single(x => x.ReferentId == root);
        adj.Total.Should().Be(-20_000m);
        _rig.Base.Rows($"SELECT Quantity FROM \"TransactionItem\" WHERE TransactionId = {adj.Id}").Select(x => decimal.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).Should().Equal([-2m]);
        sink.Locked.Should().ContainSingle(x => x.SequenceEqual(new[] { coca }), "khoá sản phẩm TRƯỚC lần ghi đầu (A-125)");
        sink.Inserted.Should().Contain(x => x.Row.ReferentId == root && x.Items.Single().Quantity == -2m, "dòng kho ÂM qua K59 (R-08-08-28)");
    }

    [Fact]
    public async Task PhanTram_ChiaThanhPhanTheoPhanConLai_SplitCapped()
    {
        var root = ClosedRoot();
        PayRoom(110_000m);
        _rig.Base.Execute($"UPDATE \"Transaction\" SET Total = 110000, TotalFirstTax = 100000, TotalService = 5000, TotalTax = 5000, Price = 100000 WHERE Id = {root}");
        var r = await Request().Service.Adjust(Cmd("adj-pc", false, [new FolioAdjustLine { Kind = "edit", RootId = root, Mode = "percent", Percent = 30 }], Refund(33_000m)));

        r.Status.Should().BeTrue(r.Message);
        var adj = (await Request().RowsAsync()).Single(x => x.ReferentId == root);
        (adj.Total, adj.TotalFirstTax, adj.TotalService, adj.TotalTax).Should().Be((-33_000m, -30_000m, -1_500m, -1_500m), "D = 30% × 110 000; trước thuế / phí theo tỷ lệ PHẦN CÒN LẠI, thuế nhận phần dư (R-08-08-9)");
        adj.Quantity.Should().Be(-0.3m);
    }

    [Fact]
    public async Task DaoDauTienMatCaDaChot_HasRealCashKhong_HopLe_TienMatCaMo_BiChan()
    {
        var closedShift = _rig.Base.SeedRaw("Shift", ("HotelId", 1), ("UserId", FolioRig.Manager), ("Status", 1), ("OpenedAt", "2026-11-20 08:00:00"), ("OpeningCash", "0.0"), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", FolioRig.Manager));
        var myShift = _rig.Base.SeedRaw("Shift", ("HotelId", 1), ("UserId", FolioRig.Owner), ("Status", 0), ("OpenedAt", "2026-11-21 08:00:00"), ("OpeningCash", "0.0"), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", FolioRig.Owner));
        var cashPay = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CashService, -50_000m, nature: 1, paymentKind: 0, dateSystem: Yesterday, shiftId: closedShift, isCash: true);
        var openPay = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CashService, -20_000m, nature: 1, paymentKind: 0, dateSystem: Yesterday, shiftId: myShift, isCash: true);

        var rq = Request();
        var bad = await rq.Service.Adjust(Cmd("adj-c0", false, [new FolioAdjustLine { Kind = "reverse", RootId = openPay, HasRealCash = false }], Pay(20_000m)));
        bad.Data.Should().NotBeNull(bad.Message + rq.Errors);
        bad.Data.ResultCode.Should().Be(FolioRules.CodeCashFlagInvalid, "chỉ chọn Không cho tiền mặt của ca ĐÃ chốt (R-08-08-14)");

        var ok = await Request().Service.Adjust(Cmd("adj-c1", false, [new FolioAdjustLine { Kind = "reverse", RootId = cashPay, HasRealCash = false }], Pay(50_000m)));
        ok.Status.Should().BeTrue(ok.Message);
        var counter = (await Request().RowsAsync()).Single(x => x.ReferentId == cashPay);
        (counter.HasRealCash, counter.ShiftId, counter.Total).Should().Be((false, (int?)myShift, 50_000m), "đối ứng thuộc ca MỞ của người làm, HasRealCash 0");
    }

    [Fact]
    public async Task DongCanCongNoDoiTac_ThanhCong_KhiDoiTacKhacKhachLe()
    {
        var root = ClosedRoot();
        var group = _rig.Base.SeedRaw("PartnerGroup", ("HotelId", 1), ("Code", "CTY"), ("Name", "Công ty"), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var partner = _rig.Base.SeedRaw("Partner", ("HotelId", 1), ("PartnerGroupId", group), ("Code", "C1"), ("Name", "Công ty 1"), ("IsDefault", 0), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        _rig.Base.Execute($"UPDATE \"Reservation\" SET PartnerId = {partner} WHERE Id = {_rig.Reservation}");
        var debt = _rig.SeedPaymentService("CN", 3);
        var add = new FolioAdjustLine { Kind = "add", ServiceId = _rig.WaterService, Price = 25_000m, Quantity = 1 };

        var r = await Request().Service.Adjust(Cmd("adj-rv", false, [add], new FolioAdjustBalanceLine { Kind = 3, ServiceId = debt, Amount = 25_000m, Page = 1 }));

        r.Status.Should().BeTrue(r.Message);
        var bal = (await Request().RowsAsync()).Single(x => x.ServiceId == debt);
        (bal.Nature, bal.PaymentKind, bal.Total, bal.PostMode).Should().Be(((byte)1, (byte?)3, -25_000m, (byte?)1));
        _ = root;
    }

    [Fact]
    public async Task TranCf10_TinhCaDongCan_ErrLimit()
    {
        _rig.SetHotel(batchSize: 1);
        var root = ClosedRoot();
        (await Request().Service.Adjust(Cmd("adj-13", false, [EditAmount(root, 10_000m)], Refund(10_000m)))).Data.ResultCode.Should().Be(FolioRules.CodeErrLimit);
        _rig.Transactions().Should().Be(1);
    }

    [Fact]
    public async Task Idor_GocKhachSan2_TuChoi_VaGuiLaiCungMa_ErrDup()
    {
        var root = ClosedRoot();
        PayRoom(100_000m);
        var (otherRes, otherRoom) = _rig.SeedOtherBooking(2, "BK-H2");
        var foreign = _rig.SeedTransaction(otherRes, otherRoom, _rig.WaterService, 100_000m, hotelId: 2, dateSystem: Yesterday);
        (await Request().Service.Adjust(Cmd("adj-14", false, [EditAmount(foreign, 10_000m)], Refund(10_000m)))).Data.ResultCode.Should().Be(FolioRules.CodeHotelMismatch);

        var cmd = Cmd("adj-15", false, [EditAmount(root, 10_000m)], Refund(10_000m));
        (await Request().Service.Adjust(cmd)).Status.Should().BeTrue();
        var after = _rig.Transactions();
        var again = await Request().Service.Adjust(cmd);
        again.Data.ResultCode.Should().Be("ERR-DUP");
        _rig.Transactions().Should().Be(after);
    }
}
