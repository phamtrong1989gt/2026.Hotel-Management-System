using App.Modules.PMS.Application.Command;
using Entity = App.Modules.PMS.Domain.Transaction;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀNH VI Thanh toán thay khách bỏ đi (M11, R-08-03-26/27) và Thanh toán các bill còn số dư (M12, R-08-03-28…31) — ĐỢT 2 (A-111): trần theo BILL, dấu, cổng ca tiền mặt, cộng dồn theo khoá bill trước khi so, IDOR khách sạn khác, nguyên tử, RequestId, khoá.
/// Mỗi nhánh có ĐỘT BIẾN (bỏ kiểm ⇒ đỏ) — danh sách ở báo cáo của lượt.
/// </summary>
public sealed class FolioPayMoreTests : IDisposable
{
    private readonly FolioRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task<int> OweAsync(FolioRequest request, decimal quantity = 2m, int page = 1, int? folio = -1)
        => await _rig.PostAsync(request, _rig.WaterService, quantity, "svc-" + Guid.NewGuid().ToString("N")[..8], folioRoom: folio, page: page);

    // ───────────── M11 · Thanh toán thay khách bỏ đi ─────────────

    [Fact]
    public async Task ThayKhachBoDi_GhiThanhToanThat_LyDoOQuyNote_VaNhatKy_BillVeKhong()
    {
        var request = _rig.Request(FolioRig.Owner);
        await OweAsync(request);   // nợ 40,000

        var response = await request.Service.PostPaymentOnBehalf(_rig.OnBehalf(_rig.CardService, 40_000m, "ob-1", reason: "  Khách bỏ đi lúc 3h  "));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data.BillBalance.Should().Be(0m);
        var row = (await request.RowsAsync()).Single(x => x.Nature == 1);
        (row.Total, row.PaymentKind, row.Note, row.PostMode, row.Quantity).Should().Be((-40_000m, (byte)0, "Khách bỏ đi lúc 3h", (byte?)0, 1m), "là thanh toán THẬT (PaymentKind 0), lý do cắt khoảng trắng ở Note");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Thanh toán thay khách bỏ đi%Khách bỏ đi lúc 3h%'").Should().Be(1, "lý do vào nhật ký");
    }

    [Fact]
    public async Task ThayKhachBoDi_VuotSoConNo_ONBEHALF_CAP_BillKhongNo_BILL_NO_DEBT_GhiDungSoNoThiDuoc()
    {
        var request = _rig.Request(FolioRig.Owner);
        var noDebt = await request.Service.PostPaymentOnBehalf(_rig.OnBehalf(_rig.CardService, 1m, "ob-0"));   // bill chưa có giao dịch
        await OweAsync(request);
        var rowsBefore = _rig.Transactions();

        var tooMuch = await request.Service.PostPaymentOnBehalf(_rig.OnBehalf(_rig.CardService, 40_001m, "ob-1"));
        var exact = await request.Service.PostPaymentOnBehalf(_rig.OnBehalf(_rig.CardService, 40_000m, "ob-2"));
        var again = await request.Service.PostPaymentOnBehalf(_rig.OnBehalf(_rig.CardService, 1m, "ob-3"));

        noDebt.Data.ResultCode.Should().Be("BILL_NO_DEBT");
        noDebt.Message.Should().Be("Bill không có số còn nợ để thanh toán thay");
        tooMuch.Data.ResultCode.Should().Be("ONBEHALF_CAP");
        tooMuch.Message.Should().Be("Số tiền vượt số còn nợ 40.000 của bill");
        exact.Status.Should().BeTrue(exact.Message + request.Errors);
        again.Data.ResultCode.Should().Be("BILL_NO_DEBT", "bill đã về 0 ⇒ không còn nợ để trả thay");
        _rig.Transactions().Should().Be(rowsBefore + 1, "chỉ lần ghi đúng số nợ thành công");
    }

    [Fact]
    public async Task ThayKhachBoDi_BillAm_ChanKhongGhiGi_VaThieuLyDoHoacQua500KyTu_BiChan()
    {
        var request = _rig.Request(FolioRig.Owner);
        (await request.Service.PostPayment(_rig.Payment(_rig.CardService, 70_000m, requestId: "dep"))).Status.Should().BeTrue();   // khách thừa tiền: bill ÂM
        var rowsBefore = _rig.Transactions();

        var negative = await request.Service.PostPaymentOnBehalf(_rig.OnBehalf(_rig.CardService, 10_000m, "ob-1"));
        var noReason = await request.Service.PostPaymentOnBehalf(_rig.OnBehalf(_rig.CardService, 10_000m, "ob-2", reason: "   "));
        var longReason = await request.Service.PostPaymentOnBehalf(_rig.OnBehalf(_rig.CardService, 10_000m, "ob-3", reason: new string('x', 501)));

        await _rig.AssertRejectedAsync(request, negative, "BILL_NO_DEBT", rowsBefore);
        noReason.Message.Should().Be("Hãy nhập lý do");
        longReason.Message.Should().Be("Lý do tối đa 500 ký tự");
        _rig.Transactions().Should().Be(rowsBefore);
    }

    [Fact]
    public async Task ThayKhachBoDi_TienMat_CanCaMoCuaChinhNguoiGhi_VaShiftIdKhop_ChuyenKhoanKhongCanCa()
    {
        var request = _rig.Request(FolioRig.Owner);
        await OweAsync(request, 5m);   // nợ 100,000
        var noShift = await request.Service.PostPaymentOnBehalf(_rig.OnBehalf(_rig.CashService, 30_000m, "ob-1"));
        var byTransfer = await request.Service.PostPaymentOnBehalf(_rig.OnBehalf(_rig.CardService, 10_000m, "ob-2"));
        var shift = await _rig.Shift.OpenAsync(FolioRig.Owner, 1_000_000m);
        var withShift = await request.Service.PostPaymentOnBehalf(_rig.OnBehalf(_rig.CashService, 30_000m, "ob-3"));

        noShift.Data.ResultCode.Should().Be("CA_CHUA_MO");
        byTransfer.Status.Should().BeTrue(byTransfer.Message + request.Errors);
        withShift.Status.Should().BeTrue(withShift.Message + request.Errors);
        var rows = await request.RowsAsync();
        rows.Single(x => x.Id == byTransfer.Data.TransactionIds.Single()).ShiftId.Should().BeNull("chuyển khoản không gắn ca khi chưa mở ca");
        rows.Single(x => x.Id == withShift.Data.TransactionIds.Single()).ShiftId.Should().Be(shift);
        (await request.Cash.AggregateAsync(shift)).CashIn.Should().Be(30_000m, "số tiền mặt của ca khớp khoản thay khách");
    }

    [Fact]
    public async Task ThayKhachBoDi_DonHoacDichVuKhachSanKhac_HOTEL_MISMATCH_GuiLaiCungRequestId_ErrDup_KhoaDocQuyenNgayTuDau()
    {
        var (foreignOrder, _) = _rig.SeedOtherBooking(2, "BK-H2");
        var foreignService = _rig.SeedService(_rig.PayType, "CK2", "Chuyển khoản H2", hotelId: 2);
        var request = _rig.Request(FolioRig.Owner);
        await OweAsync(request);
        var rowsBefore = _rig.Transactions();

        var foreignReservation = _rig.OnBehalf(_rig.CardService, 1_000m, "x-1");
        foreignReservation.ReservationId = foreignOrder;
        var byOrder = await request.Service.PostPaymentOnBehalf(foreignReservation);
        var byService = await request.Service.PostPaymentOnBehalf(_rig.OnBehalf(foreignService, 1_000m, "x-2"));
        await _rig.AssertRejectedAsync(request, byOrder, "HOTEL_MISMATCH", rowsBefore);
        await _rig.AssertRejectedAsync(request, byService, "HOTEL_MISMATCH", rowsBefore);
        request.Journal.Clear();
        var ok = await request.Service.PostPaymentOnBehalf(_rig.OnBehalf(_rig.CardService, 1_000m, "same"));
        var dup = await request.Service.PostPaymentOnBehalf(_rig.OnBehalf(_rig.CardService, 5_000m, "same"));

        ok.Status.Should().BeTrue(ok.Message + request.Errors);
        dup.Data.ResultCode.Should().Be("ERR-DUP");
        _rig.Transactions().Should().Be(rowsBefore + 1);
        request.Journal[1].Should().Be($"reservation:{_rig.Reservation}:X:tx=True", "khoá ĐỘC QUYỀN ngay từ đầu rồi mới đọc số dư (R-08-03-27)");
    }

    // ───────────── M12 · Thanh toán các bill còn số dư ─────────────

    private async Task<(int OtherRoom, int RefundService)> SeedBillsAsync(FolioRequest request)
    {
        var otherRoom = _rig.SeedRoom(_rig.Reservation);
        var refund = _rig.SeedPaymentService("HT", 2);
        await OweAsync(request, 2m);                             // Folio phòng chính · trang 1: +40,000
        await OweAsync(request, 1m, page: 2);                    // Folio phòng chính · trang 2: +20,000
        (await request.Service.PostPayment(_rig.Payment(_rig.CardService, 5_000m, requestId: "main", folioRoom: null))).Status.Should().BeTrue();   // MAIN · trang 1: −5,000
        return (otherRoom, refund);
    }

    [Fact]
    public async Task TatCaBill_MoiBillMotDong_DuongTraBangPayment_AmHoanBangRefund_MoiBillVeDungKhong()
    {
        var request = _rig.Request(FolioRig.Owner);
        var (_, refund) = await SeedBillsAsync(request);
        var rowsBefore = _rig.Transactions();

        var response = await request.Service.PostPaymentAllBills(_rig.PayAll("all-1", _rig.CardService, refund, (_rig.Room, 1, 40_000m), (_rig.Room, 2, 20_000m), (null, 1, -5_000m)));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data.TransactionIds.Should().HaveCount(3);
        _rig.Transactions().Should().Be(rowsBefore + 3);
        var rows = (await request.RowsAsync()).Where(x => response.Data.TransactionIds.Contains(x.Id)).OrderBy(x => x.Id).ToList();
        rows.Select(x => (x.FolioReservationRoomId, x.Page, x.Total, x.PaymentKind)).Should().Equal(
            [(null, 1, 5_000m, (byte?)2), (_rig.Room, 1, -40_000m, (byte?)0), (_rig.Room, 2, -20_000m, (byte?)0)], "dư dương ⇒ Payment −số dư; dư âm ⇒ Refund +|số dư|; sắp theo (Folio, trang)");
        var bills = await request.Service.SearchBills(new FolioBillSearchCommand { ReservationId = _rig.Reservation, BalanceSign = "NonZero" });
        bills.Data.Should().BeEmpty("mọi bill về ĐÚNG 0");
        (await request.Service.GetFolio(new FolioOverviewQuery { ReservationId = _rig.Reservation })).Data.TotalBalance.Should().Be(0m);
    }

    [Fact]
    public async Task TatCaBill_SoDuDaDoiSoVoiKyVong_ERR_STATE_KhongGhiDongNao_LuuTheoRequestId()
    {
        var request = _rig.Request(FolioRig.Owner);
        var (_, refund) = await SeedBillsAsync(request);
        var rowsBefore = _rig.Transactions();

        var stale = await request.Service.PostPaymentAllBills(_rig.PayAll("all-1", _rig.CardService, refund, (_rig.Room, 1, 40_000m), (_rig.Room, 2, 99_000m)));
        var staleAgain = await request.Service.PostPaymentAllBills(_rig.PayAll("all-1", _rig.CardService, refund, (_rig.Room, 1, 40_000m)));

        stale.Status.Should().BeFalse();
        stale.Data.ResultCode.Should().Be("ERR-STATE");
        stale.Message.Should().Be($"Số dư của bill (Folio phòng chưa xếp, trang 2) đã đổi từ còn nợ 99.000 sang còn nợ 20.000, hãy mở lại hộp thoại");
        staleAgain.Data.ResultCode.Should().Be("ERR-STATE", "ERR-STATE lưu theo RequestId ⇒ phát lại câu cũ");
        _rig.Transactions().Should().Be(rowsBefore, "một bill lệch ⇒ KHÔNG ghi dòng nào (kể cả bill đúng)");
    }

    [Fact]
    public async Task TatCaBill_MotBillHaiCap_ERR_INPUT_KhongTraGapDoi_VaThieuHoacRongDanhSach_ERR_INPUT()
    {
        var request = _rig.Request(FolioRig.Owner);
        await OweAsync(request, 2m);   // 40,000
        var rowsBefore = _rig.Transactions();

        var twice = await request.Service.PostPaymentAllBills(_rig.PayAll("a", _rig.CardService, null, (_rig.Room, 1, 40_000m), (_rig.Room, 1, 40_000m)));
        var summed = await request.Service.PostPaymentAllBills(_rig.PayAll("b", _rig.CardService, null, (_rig.Room, 1, 20_000m), (_rig.Room, 1, 20_000m)));
        var none = await request.Service.PostPaymentAllBills(_rig.PayAll("c", _rig.CardService, null));
        var missing = _rig.PayAll("d", _rig.CardService, null);
        missing.ExpectedBillBalances = null;
        var noList = await request.Service.PostPaymentAllBills(missing);
        var zero = await request.Service.PostPaymentAllBills(_rig.PayAll("e", _rig.CardService, null, (_rig.Room, 1, 0m)));

        foreach (var response in new[] { twice, summed, none, noList, zero })
            await _rig.AssertRejectedAsync(request, response, "ERR-INPUT", rowsBefore);
        _rig.Requests().Should().Be(1, "ERR-INPUT KHÔNG lưu theo RequestId (chỉ lần ghi dịch vụ đầu)");
    }

    [Fact]
    public async Task TatCaBill_QuaHaiTramBill_BiChan_KhongGhi()
    {
        var request = _rig.Request(FolioRig.Owner);
        await OweAsync(request);
        var bills = Enumerable.Range(1, 201).Select(i => ((int?)_rig.Room, i, 1_000m)).ToArray();
        var rowsBefore = _rig.Transactions();

        var response = await request.Service.PostPaymentAllBills(_rig.PayAll("a", _rig.CardService, null, bills));

        response.Status.Should().BeFalse();
        response.Message.Should().Be("Một lệnh thanh toán tối đa 200 bill, bạn đã chọn 201");
        _rig.Transactions().Should().Be(rowsBefore);
    }

    [Fact]
    public async Task TatCaBill_BillThuocFolioDaDongSoHoacTrangSai_TuChoiCaLenh_BillDungKhongBiGhi()
    {
        var closedRoom = _rig.SeedRoom(_rig.Reservation, status: 4);
        var request = _rig.Request(FolioRig.Owner);
        await OweAsync(request, 2m);
        _rig.SeedTransaction(_rig.Reservation, closedRoom, _rig.WaterService, 9_000m);
        var rowsBefore = _rig.Transactions();

        var closed = await request.Service.PostPaymentAllBills(_rig.PayAll("a", _rig.CardService, null, (_rig.Room, 1, 40_000m), (closedRoom, 1, 9_000m)));
        var badPage = await request.Service.PostPaymentAllBills(_rig.PayAll("b", _rig.CardService, null, (_rig.Room, 1, 40_000m), (_rig.Room, 100, 1_000m)));

        await _rig.AssertRejectedAsync(request, closed, "ROOM_STATE", rowsBefore);
        await _rig.AssertRejectedAsync(request, badPage, "PAGE_INVALID", rowsBefore);
        (await request.Service.SearchBills(new FolioBillSearchCommand { ReservationId = _rig.Reservation, BalanceSign = "Positive" })).Data.Select(x => x.Balance).Should().Contain(40_000m, "bill đúng không bị ghi khi cả lệnh bị từ chối");
    }

    [Fact]
    public async Task TatCaBill_ThieuDichVuChoLoaiBill_DichVuSaiLoai_MaThamChieuBatBuoc_VaDichVuKhachSanKhac()
    {
        var needsRef = _rig.SeedPaymentService("CKR", 0, requireRef: true);
        var foreignService = _rig.SeedService(_rig.PayType, "CK2", "Chuyển khoản H2", hotelId: 2);
        var request = _rig.Request(FolioRig.Owner);
        await OweAsync(request, 2m);
        var rowsBefore = _rig.Transactions();

        var noService = await request.Service.PostPaymentAllBills(_rig.PayAll("a", null, null, (_rig.Room, 1, 40_000m)));
        var wrongKind = await request.Service.PostPaymentAllBills(_rig.PayAll("b", _rig.WaterService, null, (_rig.Room, 1, 40_000m)));
        var noRef = await request.Service.PostPaymentAllBills(_rig.PayAll("c", needsRef, null, (_rig.Room, 1, 40_000m)));
        var foreign = await request.Service.PostPaymentAllBills(_rig.PayAll("d", foreignService, null, (_rig.Room, 1, 40_000m)));
        var withRef = _rig.PayAll("e", needsRef, null, (_rig.Room, 1, 40_000m));
        withRef.PaymentRef = " CT-1 ";
        var ok = await request.Service.PostPaymentAllBills(withRef);

        noService.Message.Should().Be("Vui lòng chọn phương thức");
        wrongKind.Data.ResultCode.Should().Be("BINDING_MISSING");
        noRef.Message.Should().Be("Hãy nhập mã tham chiếu thanh toán");
        foreign.Data.ResultCode.Should().Be("HOTEL_MISMATCH");
        ok.Status.Should().BeTrue(ok.Message + request.Errors);
        _rig.Transactions().Should().Be(rowsBefore + 1);
        (await request.RowsAsync()).Last().PaymentRef.Should().Be("CT-1");
    }

    [Fact]
    public async Task TatCaBill_TienMat_CanCaMo_ShiftIdMoiDong_SoCuaCaKhopTongCacBill()
    {
        var request = _rig.Request(FolioRig.Owner);
        var (_, refund) = await SeedBillsAsync(request);
        var cashRefund = _rig.SeedPaymentService("HTM", 2, cash: true);
        var rowsBefore = _rig.Transactions();

        var noShift = await request.Service.PostPaymentAllBills(_rig.PayAll("a", _rig.CashService, refund, (_rig.Room, 1, 40_000m), (_rig.Room, 2, 20_000m)));
        await _rig.AssertRejectedAsync(request, noShift, "CA_CHUA_MO", rowsBefore);
        var shift = await _rig.Shift.OpenAsync(FolioRig.Owner, 1_000_000m);
        var ok = await request.Service.PostPaymentAllBills(_rig.PayAll("b", _rig.CashService, cashRefund, (_rig.Room, 1, 40_000m), (_rig.Room, 2, 20_000m), (null, 1, -5_000m)));

        ok.Status.Should().BeTrue(ok.Message + request.Errors);
        var rows = (await request.RowsAsync()).Where(x => ok.Data.TransactionIds.Contains(x.Id)).ToList();
        rows.Should().OnlyContain(x => x.ShiftId == shift && x.IsCash);
        var aggregate = await request.Cash.AggregateAsync(shift);
        (aggregate.CashIn, aggregate.CashOut).Should().Be((60_000m, 5_000m), "Payment −40,000 −20,000 vào CashIn; Refund +5,000 vào CashOut");
    }

    [Fact]
    public async Task TatCaBill_NguyenTu_MotDichVuHoacBillLoiThiBillKhacKhongGhi_VaGuiLaiCungRequestId_ErrDup_KhoaDocQuyen()
    {
        var request = _rig.Request(FolioRig.Owner);
        await OweAsync(request, 2m);
        var rowsBefore = _rig.Transactions();
        request.Journal.Clear();

        var first = await request.Service.PostPaymentAllBills(_rig.PayAll("same", _rig.CardService, null, (_rig.Room, 1, 40_000m)));
        var dup = await request.Service.PostPaymentAllBills(_rig.PayAll("same", _rig.CardService, null, (_rig.Room, 1, 40_000m)));

        first.Status.Should().BeTrue(first.Message + request.Errors);
        dup.Data.ResultCode.Should().Be("ERR-DUP");
        _rig.Transactions().Should().Be(rowsBefore + 1);
        request.Journal[1].Should().Be($"reservation:{_rig.Reservation}:X:tx=True");
    }

    [Fact]
    public async Task TatCaBill_FolioKhachSanKhacHoacDonKhac_HOTEL_MISMATCH_KhongGhi()
    {
        var (foreignOrder, foreignRoom) = _rig.SeedOtherBooking(2, "BK-H2");
        var (_, otherOrderRoom) = _rig.SeedOtherBooking(1, "BK-2");
        var request = _rig.Request(FolioRig.Owner);
        await OweAsync(request, 2m);
        var rowsBefore = _rig.Transactions();

        var foreignFolio = await request.Service.PostPaymentAllBills(_rig.PayAll("a", _rig.CardService, null, (foreignRoom, 1, 1_000m)));
        var otherOrderFolio = await request.Service.PostPaymentAllBills(_rig.PayAll("b", _rig.CardService, null, (otherOrderRoom, 1, 1_000m)));
        var command = _rig.PayAll("c", _rig.CardService, null, (_rig.Room, 1, 40_000m));
        command.ReservationId = foreignOrder;
        var foreignReservation = await request.Service.PostPaymentAllBills(command);

        await _rig.AssertRejectedAsync(request, foreignFolio, "HOTEL_MISMATCH", rowsBefore);
        await _rig.AssertRejectedAsync(request, foreignReservation, "HOTEL_MISMATCH", rowsBefore);
        otherOrderFolio.Status.Should().BeFalse("Folio của đơn khác cùng khách sạn không phải phòng của đơn của đơn này");
        _rig.Transactions().Should().Be(rowsBefore);
    }
}
