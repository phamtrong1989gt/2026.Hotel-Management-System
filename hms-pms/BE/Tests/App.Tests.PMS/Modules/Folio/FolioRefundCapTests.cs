using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀNH VI «trần hoàn = tiền thật đã thu ròng» (A-232, F-08-03 R-08-03-13 / R-08-03-28, F-08-08 R-08-08-16, review K1-2 / K3-2): MỘT cửa kiểm <c>EnsureRefundAllowed</c> cho cả ba đường tạo dòng Hoàn tiền —
/// lệnh Hoàn tiền (theo BILL), Thanh toán các bill còn số dư (theo BILL, từ chối CẢ lệnh) và dòng cân Điều chỉnh sau Check-out (theo CẢ ĐƠN, kiểm cả xem trước) — cộng DTO bill trả <c>RefundableMax</c>.
/// Mỗi nhánh có đột biến ở báo cáo của lượt (bỏ kiểm ⇒ đỏ).
/// </summary>
public sealed class FolioRefundCapTests : IDisposable
{
    private const string Yesterday = "2026-11-20 00:00:00";
    private const string CapBill = "Hoàn tiền vượt số tiền thật đã thu của bill: chỉ hoàn được tối đa ";
    private const string CapOrder = "Hoàn tiền vượt số tiền thật đã thu của đơn: chỉ hoàn được tối đa ";
    private const string HintBill = ". Phần thừa đến từ công nợ đối tác: hãy huỷ khoản công nợ rồi ghi lại số đúng";
    private const string HintOrder = ". Phần thừa đến từ công nợ đối tác: hãy đảo khoản công nợ trong cùng lần điều chỉnh rồi ghi dòng cân công nợ đúng số";

    private readonly FolioRig _rig = new();
    private readonly AdjustSupport _adjust;
    private readonly int _refund;

    public FolioRefundCapTests()
    {
        _rig.SetHotel();
        _refund = _rig.SeedPaymentService("HT", 2);
        _adjust = new AdjustSupport(_rig, _refund);
    }

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    // ───────────── gieo sổ ─────────────

    /// <summary>Dịch vụ doanh thu dương (nợ) hoặc ÂM (giảm giá) ở bill (Folio phòng chính, trang <paramref name="page"/>).</summary>
    private int Revenue(decimal total, int page = 1, int? folio = -1, string date = "2026-11-21 00:00:00")
        => _rig.SeedTransaction(_rig.Reservation, folio == -1 ? _rig.Room : folio, _rig.WaterService, total, page: page, nature: 0, dateSystem: date, useRoom: _rig.Room);

    /// <summary>Dòng thanh toán đã ghi sẵn: kind 0 Thanh toán, 1 Đặt cọc, 3 Công nợ (số dương nhập vào, sổ ghi âm).</summary>
    private int Paid(decimal amount, byte kind = 0, int page = 1, int? folio = -1, string date = "2026-11-21 00:00:00")
        => _rig.SeedTransaction(_rig.Reservation, folio == -1 ? _rig.Room : folio, _rig.CardService, -amount, page: page, nature: 1, paymentKind: kind, dateSystem: date);

    private async Task<(bool Ok, string Code, string Message, long Rows)> RefundAsync(FolioRequest request, decimal amount, string id, int page = 1, int? folio = -1)
    {
        var rowsBefore = _rig.Transactions();
        var response = await request.Service.PostPayment(_rig.Payment(_refund, amount, kind: 2, requestId: id, folioRoom: folio, page: page));
        return (response.Status, response.Data?.ResultCode ?? string.Empty, response.Message ?? string.Empty, _rig.Transactions() - rowsBefore);
    }

    // ───────────── Lệnh Hoàn tiền (theo BILL) ─────────────

    [Fact]
    public async Task HoanTien_BillThuaDoCongNo_Chan_CauTienThatCongCauCongNo_KhongGhi()
    {
        Revenue(100_000m);
        Paid(100_000m, kind: 3);   // công nợ đối tác 100.000 trả hết bill
        Revenue(-30_000m);         // giảm giá 30.000 ⇒ bill thừa 30.000 nhưng không phải tiền thật
        var request = _rig.Request(FolioRig.Owner);

        var result = await RefundAsync(request, 30_000m, "r-1");

        (result.Ok, result.Code, result.Rows).Should().Be((false, "REFUND_CAP", 0L), "REFUND_CAP và KHÔNG ghi dòng nào");
        result.Message.Should().Be(CapBill + "0" + HintBill);
    }

    [Fact]
    public async Task HoanTien_BillThuaDoGiamGiaKhongCoTienThat_Chan_KhongCauCongNo()
    {
        Revenue(-30_000m);   // chỉ giảm giá, khách chưa trả đồng nào
        var request = _rig.Request(FolioRig.Owner);

        var result = await RefundAsync(request, 30_000m, "r-1");

        (result.Ok, result.Code, result.Rows).Should().Be((false, "REFUND_CAP", 0L));
        result.Message.Should().Be(CapBill + "0", "không có công nợ ⇒ không nối câu công nợ");
    }

    [Fact]
    public async Task HoanTien_DungBangTienThat_Ghi_VuotMotDongThiChan_CauNeuSoToiDa()
    {
        Paid(30_000m);      // tiền thật 30.000
        Revenue(-50_000m);  // giảm giá 50.000 ⇒ bill thừa 80.000, tiền thật chỉ 30.000
        var request = _rig.Request(FolioRig.Owner);

        var over = await RefundAsync(request, 30_001m, "r-1");
        var exact = await RefundAsync(request, 30_000m, "r-2");
        var again = await RefundAsync(request, 1m, "r-3");

        (over.Ok, over.Code, over.Rows).Should().Be((false, "REFUND_CAP", 0L));
        over.Message.Should().Be(CapBill + "30.000", "[M] = trần hoàn = min(số thừa 80.000, tiền thật 30.000)");
        (exact.Ok, exact.Rows).Should().Be((true, 1L), exact.Message + request.Errors);
        (again.Ok, again.Code).Should().Be((false, "REFUND_CAP"), "tiền thật đã hoàn hết (Hoàn tiền đã ghi được TRỪ khỏi tiền thật)");
        again.Message.Should().Be(CapBill + "0");
    }

    [Fact]
    public async Task HoanTien_DatCocDuocTinhVaoTienThat()
    {
        Paid(50_000m, kind: 1);   // cọc 50.000 (tiền thật)
        Revenue(-10_000m);        // giảm giá 10.000 ⇒ thừa 60.000
        var request = _rig.Request(FolioRig.Owner);

        var over = await RefundAsync(request, 50_001m, "r-1");
        var exact = await RefundAsync(request, 50_000m, "r-2");

        over.Message.Should().Be(CapBill + "50.000", "Đặt cọc là tiền thật");
        (exact.Ok, exact.Rows).Should().Be((true, 1L), exact.Message + request.Errors);
    }

    [Fact]
    public async Task HoanTien_VuotSoKhachDangThua_GiuNguyenCauCu_KemGoiYBillKhac()
    {
        var other = _rig.SeedRoom(_rig.Reservation);
        Paid(30_000m);       // tiền thật 30.000 ở bill chính
        Revenue(-50_000m);   // thừa 80.000
        _rig.SeedTransaction(_rig.Reservation, other, _rig.WaterService, -9_000m);   // bill khác (Folio phòng 2) thừa 9.000
        var request = _rig.Request(FolioRig.Owner);

        var overSurplus = await RefundAsync(request, 80_001m, "r-1");
        var hint = await RefundAsync(request, 1m, "r-2", folio: null);   // bill MAIN không thừa, bill khác đang thừa

        (overSurplus.Code, overSurplus.Rows).Should().Be(("REFUND_CAP", 0L));
        overSurplus.Message.Should().Be("Hoàn tiền vượt số khách đang thừa 80.000", "vượt SỐ THỪA ⇒ giữ câu cũ, không nhảy sang câu tiền thật (R-08-03-13)");
        hint.Message.Should().Be($"Hoàn tiền vượt số khách đang thừa 0. Tiền thừa đang ở Folio phòng chưa xếp, trang 1 (30.000), hãy hoàn ở đó",
            "chỉ trỏ bill còn TRẦN hoàn > 0 và số trong ngoặc là trần (30.000), không phải số thừa 80.000; bill khác thừa 9.000 do giảm giá (trần 0) bị bỏ qua (R-08-03-13 «Bổ sung A-232 (i)»)");
    }

    [Fact]
    public async Task HoanTien_GoiYBillKhac_BillThuaMaTranKhong_KhongTroSangBill_KhongVongLap()
    {
        Revenue(1_000_000m, page: 1);
        Paid(1_000_000m, page: 1);   // bill X (trang 1): thu 1.000.000, dư 0
        Revenue(-500_000m, page: 2); // bill Y (trang 2): thừa 500.000 do giảm giá, tiền thật 0 ⇒ trần 0
        var request = _rig.Request(FolioRig.Owner);

        var result = await RefundAsync(request, 100_000m, "r-1", page: 1);

        (result.Code, result.Rows).Should().Be(("REFUND_CAP", 0L));
        result.Message.Should().Be("Hoàn tiền vượt số khách đang thừa 0", "bill Y thừa nhưng chỉ «tối đa 0» ⇒ không chỉ thu ngân sang bill cũng bị chặn (bỏ vòng lặp X → Y → «tối đa 0»)");
    }

    [Fact]
    public async Task HoanTien_GoiYBillKhac_ThuaNamTramNgan_TranHaiTramNgan_HienTran()
    {
        Revenue(1_000_000m, page: 1);
        Paid(1_000_000m, page: 1);   // bill đích: dư 0
        Paid(200_000m, page: 2);     // bill trang 2: tiền thật 200.000 …
        Revenue(-300_000m, page: 2); // … + giảm giá 300.000 ⇒ thừa 500.000, trần 200.000
        var request = _rig.Request(FolioRig.Owner);

        var result = await RefundAsync(request, 100_000m, "r-1", page: 1);

        result.Message.Should().Be($"Hoàn tiền vượt số khách đang thừa 0. Tiền thừa đang ở Folio phòng chưa xếp, trang 2 (200.000), hãy hoàn ở đó", "số trong ngoặc là TRẦN của bill (200.000), không phải số thừa 500.000");
    }

    [Fact]
    public async Task HoanTien_GoiYBillKhac_ChonBillCoTranLonNhat_KhongPhaiBillThuaNhieuNhat()
    {
        Revenue(1_000_000m, page: 1);
        Paid(1_000_000m, page: 1);   // bill đích: dư 0
        Paid(200_000m, page: 2);
        Revenue(-300_000m, page: 2); // trang 2: thừa 500.000, trần 200.000
        Paid(300_000m, page: 3);     // trang 3: thừa 300.000, trần 300.000
        var request = _rig.Request(FolioRig.Owner);

        var result = await RefundAsync(request, 100_000m, "r-1", page: 1);

        result.Message.Should().EndWith($"Tiền thừa đang ở Folio phòng chưa xếp, trang 3 (300.000), hãy hoàn ở đó", "chọn bill có TRẦN lớn nhất (trang 3), dù trang 2 thừa nhiều hơn");
    }

    [Fact]
    public async Task HoanTien_BillCoCongNoNhungGiamGiaVuotTienDv_ChanKhongNoiCauCongNo()
    {
        Revenue(100_000m);        // tiền DV 100.000
        Paid(20_000m, kind: 3);   // công nợ 20.000
        Revenue(-200_000m);       // giảm giá 200.000 vượt tiền DV ⇒ tiền DV của bill −100.000
        var request = _rig.Request(FolioRig.Owner);

        var result = await RefundAsync(request, 50_000m, "r-1");

        (result.Code, result.Rows).Should().Be(("REFUND_CAP", 0L));
        result.Message.Should().Be(CapBill + "0", "tiền DV âm: huỷ công nợ cũng không hoàn được ⇒ KHÔNG nối câu công nợ (R-08-03-13 «Bổ sung A-232 (ii)»)");
    }

    [Fact]
    public async Task HoanTien_TheoBill_TienThatOBillKhacKhongTinh()
    {
        Paid(100_000m, page: 2);   // tiền thật nằm ở trang 2
        Revenue(-50_000m);         // trang 1 thừa 50.000 do giảm giá
        var request = _rig.Request(FolioRig.Owner);

        var result = await RefundAsync(request, 50_000m, "r-1", page: 1);

        (result.Code, result.Rows).Should().Be(("REFUND_CAP", 0L), "trần theo BILL: tiền thật ở trang 2 không dùng để hoàn bill trang 1");
        result.Message.Should().Be(CapBill + "0");
    }

    [Fact]
    public async Task HoanTien_HoanMotPhanRoiGiamGia_TienThatDaHoanKhongHoanLai()
    {
        Revenue(100_000m);
        Paid(100_000m);
        Revenue(-50_000m);   // thừa 50.000, tiền thật 100.000
        var request = _rig.Request(FolioRig.Owner);
        (await RefundAsync(request, 50_000m, "r-1")).Ok.Should().BeTrue();   // CashNet còn 50.000, bill về 0
        Revenue(-50_000m);   // giảm thêm 50.000 ⇒ thừa 50.000, tiền thật còn 50.000
        (await RefundAsync(request, 50_000m, "r-2")).Ok.Should().BeTrue();   // CashNet về 0
        Revenue(-20_000m);   // thừa 20.000 nhưng tiền thật đã hoàn hết

        var third = await RefundAsync(request, 20_000m, "r-3");

        (third.Code, third.Rows).Should().Be(("REFUND_CAP", 0L), "Hoàn tiền đã ghi phải được TRỪ khỏi tiền thật (bỏ trừ ⇒ hoàn lại phần đã hoàn)");
        third.Message.Should().Be(CapBill + "0");
    }

    // ───────────── PAY_ALL_BILLS (theo BILL, từ chối CẢ lệnh) ─────────────

    [Fact]
    public async Task PayAll_MotBillVuongTran_TuChoiCaLenh_KhongGhiDongNao_CauCoTenBill()
    {
        Paid(30_000m, page: 1);   // trang 1: khách thừa 30.000 bằng tiền thật
        Revenue(-20_000m, page: 2);   // trang 2: khách thừa 20.000 do giảm giá, không có tiền thật
        Revenue(40_000m, page: 3);    // trang 3: còn nợ 40.000 (bill hợp lệ đứng trước / sau cũng phải bị từ chối theo)
        var request = _rig.Request(FolioRig.Owner);
        var rowsBefore = _rig.Transactions();

        var response = await request.Service.PostPaymentAllBills(_rig.PayAll("all-1", _rig.CardService, _refund, (_rig.Room, 1, -30_000m), (_rig.Room, 2, -20_000m), (_rig.Room, 3, 40_000m)));

        response.Status.Should().BeFalse(response.Message);
        response.Data.ResultCode.Should().Be("REFUND_CAP");
        response.Message.Should().Be($"Bill (Folio phòng chưa xếp, trang 2): " + CapBill + "0", "câu có tên bill vướng");
        _rig.Transactions().Should().Be(rowsBefore, "một bill vướng ⇒ từ chối CẢ lệnh, không ghi dòng nào");
    }

    [Fact]
    public async Task PayAll_BillVuongCoCongNo_NoiCauCongNo_VaBillKhongVuongThiGhiBinhThuong()
    {
        Revenue(100_000m, page: 2);
        Paid(100_000m, kind: 3, page: 2);   // công nợ
        Revenue(-30_000m, page: 2);         // thừa 30.000 không phải tiền thật
        Paid(30_000m, page: 1);             // trang 1 thừa 30.000 tiền thật
        var request = _rig.Request(FolioRig.Owner);
        var rowsBefore = _rig.Transactions();

        var blocked = await request.Service.PostPaymentAllBills(_rig.PayAll("all-1", _rig.CardService, _refund, (_rig.Room, 1, -30_000m), (_rig.Room, 2, -30_000m)));
        var onlyOk = await request.Service.PostPaymentAllBills(_rig.PayAll("all-2", _rig.CardService, _refund, (_rig.Room, 1, -30_000m)));

        blocked.Data.ResultCode.Should().Be("REFUND_CAP");
        blocked.Message.Should().Be($"Bill (Folio phòng chưa xếp, trang 2): " + CapBill + "0" + HintBill);
        onlyOk.Status.Should().BeTrue(onlyOk.Message + request.Errors);
        _rig.Transactions().Should().Be(rowsBefore + 1, "chỉ lệnh sau (bill hợp lệ) ghi 1 dòng");
    }

    // ───────────── Điều chỉnh sau Check-out (theo CẢ ĐƠN) ─────────────

    [Fact]
    public async Task DieuChinhSauCheckout_ThuTienOBillPhong_GiamGiaVaHoanOSoQuyChung_DuocGhi()
    {
        var root = _adjust.ClosedRoot(100_000m);
        _adjust.PayRoom(100_000m);   // khách trả 100.000 ở bill PHÒNG; dòng điều chỉnh + dòng cân ghi vào sổ quỹ chung (R-08-08-2)
        var request = _adjust.Request();

        var result = await request.Service.Adjust(_adjust.Cmd("adj-1", false, [AdjustSupport.EditAmount(root, 30_000m)], _adjust.Refund(30_000m)));

        result.Status.Should().BeTrue(result.Message + request.Errors);
        var rows = await request.RowsAsync();
        rows.Should().Contain(x => x.PaymentKind == 2 && x.FolioReservationRoomId == null && x.Total == 30_000m, "dòng hoàn ghi ở SỔ QUỸ CHUNG dù tiền thật nằm ở bill phòng — phạm vi ĐƠN, không phải bill");
    }

    [Fact]
    public async Task DieuChinhSauCheckout_DonChiCoCongNo_Chan_CauDaoCongNo_XemTruocCungChan()
    {
        var root = _adjust.ClosedRoot(100_000m);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CardService, -100_000m, nature: 1, paymentKind: 3, dateSystem: Yesterday);   // công nợ đối tác trả hết bill phòng, không có tiền thật
        var request = _adjust.Request();
        var rowsBefore = _rig.Transactions();

        var preview = await request.Service.Adjust(_adjust.Cmd(null, true, [AdjustSupport.EditAmount(root, 30_000m)], _adjust.Refund(30_000m)));
        var write = await request.Service.Adjust(_adjust.Cmd("adj-1", false, [AdjustSupport.EditAmount(root, 30_000m)], _adjust.Refund(30_000m)));

        preview.Status.Should().BeFalse("xem trước cũng chạy cửa kiểm");
        preview.Data.ResultCode.Should().Be("REFUND_CAP");
        preview.Message.Should().Be(CapOrder + "0" + HintOrder);
        write.Data.ResultCode.Should().Be("REFUND_CAP");
        write.Message.Should().Be(CapOrder + "0" + HintOrder);
        _rig.Transactions().Should().Be(rowsBefore, "huỷ toàn bộ lệnh, không ghi gì");
    }

    [Fact]
    public async Task DieuChinhSauCheckout_DonThuaDoGiamGiaKhongCoTienThat_Chan_KhongCauCongNo()
    {
        var root = _adjust.ClosedRoot(100_000m);   // khách chưa trả đồng nào; giảm giá 30.000 ⇒ bill thừa 30.000
        var request = _adjust.Request();

        var result = await request.Service.Adjust(_adjust.Cmd("adj-1", false, [AdjustSupport.EditAmount(root, 30_000m)], _adjust.Refund(30_000m)));

        result.Data.ResultCode.Should().Be("REFUND_CAP");
        result.Message.Should().Be(CapOrder + "0");
    }

    [Fact]
    public async Task DieuChinhSauCheckout_HoanVuotTienThatCuaDon_Chan_NeuSoToiDa_XemTruocCungChan()
    {
        var root = _adjust.ClosedRoot(100_000m);
        _adjust.PayRoom(20_000m);   // đơn chỉ đã thu thật 20.000 (bill phòng còn nợ 80.000)
        var request = _adjust.Request();

        // Giảm hết 100.000 ở sổ quỹ chung ⇒ dòng cân Hoàn 100.000 của bill MAIN, nhưng cả ĐƠN chỉ thừa 20.000 (bill phòng còn nợ 80.000) và chỉ đã thu thật 20.000.
        var preview = await request.Service.Adjust(_adjust.Cmd(null, true, [AdjustSupport.EditAmount(root, 100_000m)], _adjust.Refund(100_000m)));
        var write = await request.Service.Adjust(_adjust.Cmd("adj-1", false, [AdjustSupport.EditAmount(root, 100_000m)], _adjust.Refund(100_000m)));

        preview.Data.ResultCode.Should().Be("REFUND_CAP");
        preview.Message.Should().Be(CapOrder + "20.000", "[M] = min(số thừa của đơn 20.000, tiền thật 20.000)");
        write.Data.ResultCode.Should().Be("REFUND_CAP");
        write.Message.Should().Be(CapOrder + "20.000");
        _rig.Transactions().Should().Be(2, "chỉ hai dòng gieo (dịch vụ + thanh toán); lệnh bị từ chối không ghi gì");
    }

    [Fact]
    public async Task DieuChinhSauCheckout_DaoCongNoCungLanVaGhiDongCanCongNo_DuocGhi()
    {
        var root = _adjust.ClosedRoot(100_000m);
        var debtRoot = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CardService, -100_000m, nature: 1, paymentKind: 3, dateSystem: Yesterday);
        var group = _rig.Base.SeedRaw("PartnerGroup", ("HotelId", 1), ("Code", "CTY"), ("Name", "Công ty"), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var partner = _rig.Base.SeedRaw("Partner", ("HotelId", 1), ("PartnerGroupId", group), ("Code", "C1"), ("Name", "Công ty 1"), ("IsDefault", 0), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        _rig.Base.Execute($"UPDATE \"Reservation\" SET PartnerId = {partner} WHERE Id = {_rig.Reservation}");
        var debtService = _rig.SeedPaymentService("CN", 3);
        var request = _adjust.Request();

        // Đảo khoản công nợ cũ (+100.000 vào sổ quỹ chung) và giảm giá 30.000 ⇒ khách nợ 70.000 ⇒ ghi dòng cân CÔNG NỢ 70.000: không có dòng Hoàn tiền nên không chạm trần hoàn.
        var result = await request.Service.Adjust(_adjust.Cmd("adj-1", false,
            [new FolioAdjustLine { Kind = "reverse", RootId = debtRoot }, AdjustSupport.EditAmount(root, 30_000m)],
            new FolioAdjustBalanceLine { Kind = 3, ServiceId = debtService, Amount = 70_000m, Page = 1 }));

        result.Status.Should().BeTrue(result.Message + request.Errors);
        (await request.RowsAsync()).Where(x => x.FolioReservationRoomId == null && x.Page == 1).Sum(x => x.Total).Should().Be(0m, "bill sổ quỹ chung về đúng 0");
    }

    [Fact]
    public async Task DieuChinhSauCheckout_DongDaoDauThanhToanCuaChinhLenhLamGiamTienThat()
    {
        var root = _adjust.ClosedRoot(30_000m);              // bill phòng nợ 30.000 (ngày hôm qua)
        var payment = _adjust.PayRoom(100_000m);             // khách trả 100.000 ở bill phòng ⇒ bill phòng thừa 70.000, tiền thật 100.000
        var request = _adjust.Request();
        var rowsBefore = _rig.Transactions();

        // Đảo dấu khoản thanh toán 100.000 (trang 1, dòng cân Thanh toán 100.000) VÀ giảm giá 30.000 ở trang 2 (dòng cân Hoàn tiền 30.000):
        // sau các dòng KHÔNG-phải-dòng-cân của chính lệnh, tiền thật của đơn về 0 ⇒ không còn gì để hoàn dù bill phòng đang thừa 70.000.
        var result = await request.Service.Adjust(_adjust.Cmd("adj-1", false,
            [new FolioAdjustLine { Kind = "reverse", RootId = payment, Page = 1 }, new FolioAdjustLine { Kind = "edit", RootId = root, Mode = "amount", Amount = 30_000m, Page = 2 }],
            _adjust.Pay(100_000m, page: 1), _adjust.Refund(30_000m, page: 2)));

        result.Data.ResultCode.Should().Be("REFUND_CAP");
        result.Message.Should().Be(CapOrder + "0");
        _rig.Transactions().Should().Be(rowsBefore);
    }

    [Fact]
    public async Task DieuChinhSauCheckout_LenhHaiTrang_ThuTrangMotHoanTrangHai_TienThatDu_DuocGhi()
    {
        var root = _adjust.ClosedRoot(100_000m);
        _adjust.PayRoom(100_000m);   // tiền thật 100.000, bill phòng 0 ⇒ sau các dòng không-cân của lệnh số dư cả đơn = 0 (30.000 − 30.000)
        var request = _adjust.Request();
        var add = new FolioAdjustLine { Kind = "add", ServiceId = _rig.WaterService, Price = 30_000m, Quantity = 1, Page = 1 };
        var edit = new FolioAdjustLine { Kind = "edit", RootId = root, Mode = "amount", Amount = 30_000m, Page = 2 };

        var result = await request.Service.Adjust(_adjust.Cmd("adj-1", false, [add, edit], _adjust.Pay(30_000m, page: 1), _adjust.Refund(30_000m, page: 2)));

        result.Status.Should().BeTrue(result.Message + request.Errors);
        (await request.RowsAsync()).Should().Contain(x => x.PaymentKind == 2 && x.Page == 2 && x.Total == 30_000m, "trần là tiền thật của đơn (100.000), không bị hạ bởi số dư cả đơn sau dòng không-cân (0)");
    }

    [Fact]
    public async Task DieuChinhSauCheckout_DonConBillKhacDangNo_TienThatDu_DuocGhi()
    {
        var root = _adjust.ClosedRoot(100_000m);
        _adjust.PayRoom(100_000m);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 80_000m, page: 2, dateSystem: Yesterday, useRoom: _rig.Room);   // bill phòng trang 2 còn nợ 80.000
        var request = _adjust.Request();

        var result = await request.Service.Adjust(_adjust.Cmd("adj-1", false, [AdjustSupport.EditAmount(root, 30_000m)], _adjust.Refund(30_000m)));

        result.Status.Should().BeTrue(result.Message + request.Errors + " — bill khác đang nợ KHÔNG hạ trần (R-08-08-16 «Làm rõ A-232»)");
    }

    [Fact]
    public async Task DieuChinhSauCheckout_XemTruoc_DongCanDuHonSoCan_NhungKhongVuotTienThat_KhongBaoRefundCap_GhiThiBillKhongBang0()
    {
        var root = _adjust.ClosedRoot(100_000m);
        _adjust.PayRoom(100_000m);
        var request = _adjust.Request();

        var preview = await request.Service.Adjust(_adjust.Cmd(null, true, [AdjustSupport.EditAmount(root, 30_000m)], _adjust.Refund(50_000m)));   // cần 30.000, gõ 50.000
        var write = await request.Service.Adjust(_adjust.Cmd("adj-1", false, [AdjustSupport.EditAmount(root, 30_000m)], _adjust.Refund(50_000m)));

        preview.Status.Should().BeTrue(preview.Message, "xem trước vẫn thành công như trước A-232 (số dư sau ≠ 0 hiện ở kết quả)");
        write.Data.ResultCode.Should().Be(FolioRules.CodeBillNotZero, "ghi thật: dòng cân dư là lỗi «bill khác 0», không phải REFUND_CAP");
    }

    [Fact]
    public async Task DieuChinhSauCheckout_XemTruoc_DongCanDu_CanNhoHonTienThat_NhoHonDongCan_KhongBaoRefundCap()
    {
        var root = _adjust.ClosedRoot(100_000m);
        _adjust.PayRoom(40_000m);   // cần 30.000 ≤ tiền thật 40.000 < dòng cân gõ 50.000 (tái hiện BK-2 trên API thật)
        var request = _adjust.Request();

        var preview = await request.Service.Adjust(_adjust.Cmd(null, true, [AdjustSupport.EditAmount(root, 30_000m)], _adjust.Refund(50_000m)));

        preview.Status.Should().BeTrue(preview.Message + " — phần dư của dòng cân không phải REFUND_CAP");
    }

    [Fact]
    public async Task DieuChinhSauCheckout_CanLonHonTienThat_RefundCapNeuTienThat_CaXemTruocVaGhi_DongCanDuKhongDoiSoToiDa()
    {
        var root = _adjust.ClosedRoot(100_000m);
        _adjust.PayRoom(20_000m);   // cần 100.000 > tiền thật 20.000
        var request = _adjust.Request();

        var previewExact = await request.Service.Adjust(_adjust.Cmd(null, true, [AdjustSupport.EditAmount(root, 100_000m)], _adjust.Refund(100_000m)));
        var previewOver = await request.Service.Adjust(_adjust.Cmd(null, true, [AdjustSupport.EditAmount(root, 100_000m)], _adjust.Refund(150_000m)));   // gõ dư vẫn báo theo tiền thật
        var write = await request.Service.Adjust(_adjust.Cmd("adj-1", false, [AdjustSupport.EditAmount(root, 100_000m)], _adjust.Refund(100_000m)));

        foreach (var response in new[] { previewExact, previewOver, write })
        {
            response.Data.ResultCode.Should().Be("REFUND_CAP");
            response.Message.Should().Be(CapOrder + "20.000", "[M] = tiền thật đã thu ròng của đơn (20.000)");
        }
    }

    [Fact]
    public async Task DieuChinhSauCheckout_DonCoCongNoNhungTienDvAm_ChanKhongNoiCauDaoCongNo()
    {
        var root = _adjust.ClosedRoot(100_000m);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, -50_000m, useRoom: _rig.Room, dateSystem: Yesterday);                 // giảm giá cũ 50.000
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CardService, -20_000m, nature: 1, paymentKind: 3, dateSystem: Yesterday);           // công nợ 20.000
        var request = _adjust.Request();

        var result = await request.Service.Adjust(_adjust.Cmd("adj-1", false, [AdjustSupport.EditAmount(root, 100_000m)], _adjust.Refund(100_000m)));   // tiền DV của đơn: 100 − 50 − 100 = −50.000

        result.Data.ResultCode.Should().Be("REFUND_CAP");
        result.Message.Should().Be(CapOrder + "0", "tiền DV âm ⇒ đảo công nợ cũng không hoàn được ⇒ không nối câu công nợ (R-08-08-16 «Làm rõ A-232»)");
    }

    // ───────────── DTO bill: RefundableMax ─────────────

    [Fact]
    public async Task DtoBill_RefundableMax_DungTungBill_ChoPostContextVaSearchBills()
    {
        Paid(30_000m, page: 1);        // trang 1: tiền thật 30.000
        Revenue(-50_000m, page: 1);    //          + giảm giá 50.000 ⇒ thừa 80.000 ⇒ trần 30.000
        Revenue(-20_000m, page: 2);    // trang 2: thừa 20.000 do giảm giá ⇒ trần 0
        Revenue(100_000m, page: 3);    // trang 3: còn nợ ⇒ trần 0
        Paid(50_000m, kind: 1, page: 4);   // trang 4: cọc 50.000, không dịch vụ ⇒ trần 50.000
        Paid(100_000m, kind: 3, page: 5);  // trang 5: công nợ 100.000, thừa 100.000 ⇒ trần 0
        var request = _rig.Request(FolioRig.Owner);

        var context = await request.Service.GetPostContext(new FolioPostContextQuery { ReservationId = _rig.Reservation });
        var bills = await request.Service.SearchBills(new FolioBillSearchCommand { ReservationId = _rig.Reservation });

        context.Status.Should().BeTrue(context.Message);
        var fromContext = context.Data.Bills.Where(x => x.FolioReservationRoomId == _rig.Room).OrderBy(x => x.Page).Select(x => (x.Page, x.Balance, x.RefundableMax)).ToList();
        fromContext.Should().Equal([(1, -80_000m, 30_000m), (2, -20_000m, 0m), (3, 100_000m, 0m), (4, -50_000m, 50_000m), (5, -100_000m, 0m)]);
        var fromSearch = bills.Data.Where(x => x.FolioReservationRoomId == _rig.Room).OrderBy(x => x.Page).Select(x => (x.Page, x.Balance, x.RefundableMax)).ToList();
        fromSearch.Should().Equal(fromContext, "hai DTO cùng một định nghĩa");
    }

    [Fact]
    public async Task DtoBill_CheckoutCondition_RefundableMax_CungSoVoiBillCuaPostContext()
    {
        Paid(30_000m, page: 1);
        Revenue(-50_000m, page: 1);   // trang 1: thừa 80.000, trần 30.000
        Revenue(-20_000m, page: 2);   // trang 2: thừa 20.000 do giảm giá, trần 0
        var request = _rig.Request(FolioRig.Owner);

        var condition = await request.Service.CheckoutCondition(new FolioCheckoutConditionQuery { ReservationId = _rig.Reservation, FolioKey = _rig.Room });

        condition.Status.Should().BeTrue(condition.Message);
        condition.Data.Bills.OrderBy(x => x.Page).Select(x => (x.Page, x.Balance, x.RefundableMax)).Should().Equal([(1, -80_000m, 30_000m), (2, -20_000m, 0m)]);
    }

    [Fact]
    public async Task DtoBill_ConSoTrenManKhongDoi_TienThanhToanVanGomCongNo()
    {
        Revenue(100_000m);
        Paid(60_000m);
        Paid(10_000m, kind: 1);
        Paid(30_000m, kind: 3);   // công nợ
        var request = _rig.Request(FolioRig.Owner);

        var folio = await request.Service.GetFolio(new FolioOverviewQuery { ReservationId = _rig.Reservation });
        var bill = (await request.Service.SearchBills(new FolioBillSearchCommand { ReservationId = _rig.Reservation })).Data.Single();

        folio.Data.TotalPaid.Should().Be(100_000m, "«Tiền thanh toán» của màn Folio GIỮ NGUYÊN: tiền thật 70.000 + công nợ 30.000");
        folio.Data.PartnerDebt.Should().Be(30_000m);
        (bill.RevenueTotal, bill.PaymentTotal, bill.Balance, bill.RefundableMax).Should().Be((100_000m, 100_000m, 0m, 0m));
    }

    /// <summary>Phần dựng dùng chung cho các ca Điều chỉnh sau Check-out (cùng khuôn <c>FolioAdjustAfterTests</c>).</summary>
    private sealed class AdjustSupport(FolioRig rig, int refund)
    {
        private readonly FakeAllocationCheck _allocation = new();

        public FolioRequest Request() => rig.Request(allocationCheck: _allocation);

        public AdjustFolioAfterCloseCommand Cmd(string? requestId, bool preview, FolioAdjustLine[] lines, params FolioAdjustBalanceLine[] balances) => new()
        {
            Preview = preview, ReservationId = rig.Reservation, ExpectedDate = FolioRig.Today, RequestId = requestId, Reason = "Khách phản ánh giá",
            Lines = [.. lines], Balances = [.. balances],
        };

        public static FolioAdjustLine EditAmount(int root, decimal amount) => new() { Kind = "edit", RootId = root, Mode = "amount", Amount = amount };

        public FolioAdjustBalanceLine Refund(decimal amount, int page = 1) => new() { Kind = 2, ServiceId = refund, Amount = amount, Page = page };

        public FolioAdjustBalanceLine Pay(decimal amount, int page = 1) => new() { Kind = 0, ServiceId = rig.CardService, Amount = amount, Page = page };

        /// <summary>Phòng-đơn chính đã Check-out (Folio đóng sổ) + dịch vụ nước <paramref name="total"/> ngày hôm qua ở Folio phòng.</summary>
        public int ClosedRoot(decimal total)
        {
            rig.SetStatus(rig.Room, (int)EReservationRoomStatus.Checkout);
            return rig.SeedTransaction(rig.Reservation, rig.Room, rig.WaterService, total, useRoom: rig.Room, dateSystem: Yesterday);
        }

        /// <summary>Khách trả thật bằng thẻ ở bill phòng ngày hôm qua.</summary>
        public int PayRoom(decimal amount) => rig.SeedTransaction(rig.Reservation, rig.Room, rig.CardService, -amount, nature: 1, paymentKind: 0, dateSystem: Yesterday);
    }
}
