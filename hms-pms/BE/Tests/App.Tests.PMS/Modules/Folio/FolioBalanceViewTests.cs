using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀNH VI công bố số dư / bill (VW-06, VW-22), hàm «đơn hoàn tất» DC-16 và kiểm GATE-03 / GATE-04 của MOD-08 (F-08-09; ĐỢT 2 · A-111) + khối «Điều kiện trả phòng» (M24): chỉ đọc, kiểm THEO TỪNG BILL, đủ tiền phòng, phòng cuối, cô lập khách sạn.
/// Mỗi nhánh có ĐỘT BIẾN (đổi điều kiện ⇒ đỏ) — danh sách ở báo cáo của lượt.
/// </summary>
public sealed class FolioBalanceViewTests : IDisposable
{
    private readonly FolioRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private void SetStatus(int room, int status) => _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = {status} WHERE Id = {room}");

    // ───────────── DC-16 · đơn hoàn tất ─────────────

    [Fact]
    public void DonHoanTat_MoiPhongNhomCuoi_VaMoiBillBangKhong_KiemTheoTungBillKhongChiTheoTong()
    {
        FolioBillTotal Bill(int? folio, int page, decimal total) => new(folio, page, total, 1);
        IReadOnlyCollection<EReservationRoomStatus> closed = [EReservationRoomStatus.Checkout, EReservationRoomStatus.Cancel, EReservationRoomStatus.NoShow];

        FolioRules.IsOrderCompleted(closed, [Bill(1, 1, 0), Bill(null, 1, 0), Bill(1, 100, 0)]).Should().BeTrue();
        FolioRules.IsOrderCompleted(closed, []).Should().BeTrue("đơn không có giao dịch nào, mọi phòng đã ở nhóm Cuối");
        FolioRules.IsOrderCompleted([EReservationRoomStatus.Checkout, EReservationRoomStatus.Checkin], [Bill(1, 1, 0)]).Should().BeFalse("còn phòng đang ở");
        FolioRules.IsOrderCompleted([EReservationRoomStatus.Checkout, EReservationRoomStatus.Booked], [Bill(1, 1, 0)]).Should().BeFalse("còn phòng giữ chỗ");
        FolioRules.IsOrderCompleted(closed, [Bill(1, 1, 100), Bill(1, 2, -100)]).Should().BeFalse("tổng đơn và tổng Folio bằng 0 nhưng TỪNG bill khác 0");
        FolioRules.IsOrderCompleted(closed, [Bill(null, 1, 50)]).Should().BeFalse("bill của sổ quỹ chung khác 0");
        FolioRules.IsOrderCompleted([], [Bill(1, 1, 0)]).Should().BeFalse("đơn không có phòng của đơn nào không là «hoàn tất»");
    }

    [Fact]
    public async Task HamHoanTat_DocDuLieuThat_VaFolioMainDongSoKhiDonHoanTat()
    {
        var request = _rig.Request(FolioRig.Owner);
        var id = await _rig.PostAsync(request, _rig.WaterService, 1m, "s1");
        SetStatus(_rig.Room, 4);

        var withDebt = await request.BalanceView.IsOrderCompletedAsync(_rig.Reservation);
        (await request.Service.PostPayment(_rig.Payment(_rig.CardService, 20_000m, requestId: "p"))).Status.Should().BeFalse("phòng đã Checkout ⇒ không ghi thêm được");
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CardService, -20_000m, nature: 1, paymentKind: 0);
        var balanced = await request.BalanceView.IsOrderCompletedAsync(_rig.Reservation);
        var view = await request.BalanceView.GetOrderBalanceAsync(_rig.Reservation);

        withDebt.Should().BeFalse();
        balanced.Should().BeTrue();
        view!.Folios.Single(x => x.FolioReservationRoomId == null).IsClosed.Should().BeTrue("sổ quỹ chung đóng sổ khi đơn thoả DC-16");
        view.Folios.Single(x => x.FolioReservationRoomId == _rig.Room).IsClosed.Should().BeTrue();
        id.Should().BeGreaterThan(0);
        (await request.BalanceView.IsOrderCompletedAsync(999_999)).Should().BeFalse("đơn không tồn tại");
    }

    // ───────────── VW-06 theo đơn ─────────────

    [Fact]
    public async Task SoDuDon_TongMoiGiaoDichKeCaTrang100_AsOfDate_VaCongNoTreo()
    {
        var request = _rig.Request(FolioRig.Owner);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 100_000m, dateSystem: "2026-11-19 00:00:00");
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 40_000m, dateSystem: "2026-11-21 00:00:00");
        _rig.SeedTransaction(_rig.Reservation, null, _rig.CardService, -30_000m, nature: 1, paymentKind: 3, dateSystem: "2026-11-20 00:00:00");
        _rig.SeedTransaction(_rig.Reservation, null, _rig.CardService, -10_000m, nature: 1, paymentKind: 3, page: 100, dateSystem: "2026-11-20 00:00:00");   // Receivable đã huỷ
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 5_000m, dateSystem: "2026-11-25 00:00:00");   // ghi dated SAU ngày hệ thống (dữ liệu lạ)

        var all = await request.BalanceView.GetOrderBalanceAsync(_rig.Reservation);
        var asOf = await request.BalanceView.GetOrderBalanceAsync(_rig.Reservation, FolioRig.Today.AddDays(-1));
        var future = await request.BalanceView.GetOrderBalanceAsync(_rig.Reservation, FolioRig.Today.AddYears(1));
        var other = _rig.SeedOtherBooking(2, "BK-H2");

        all!.Balance.Should().Be(105_000m, "100 + 40 − 30 − 10 + 5, kể cả giao dịch trang 100");
        asOf!.Balance.Should().Be(60_000m, "chỉ giao dịch có DateSystem không sau ngày hỏi (100 − 30 − 10)");
        future!.Balance.Should().Be(100_000m, "asOfDate sau ngày hệ thống = ngày hệ thống (loại giao dịch ghi dated sau), KHÔNG báo lỗi");
        all.Folios.Select(x => (x.FolioReservationRoomId, x.Balance)).Should().Equal([((int?)null, -40_000m), (_rig.Room, 145_000m)]);
        all.ReceivableOutstanding.Should().Be(-30_000m, "chỉ Receivable hiệu lực, có dấu");
        all.EverHadReceivable.Should().BeTrue();
        (await request.BalanceView.GetOrderBalanceAsync(other.Reservation)).Should().BeNull("đơn khách sạn khác ⇒ không thấy");
    }

    // ───────────── VW-22 ─────────────

    [Fact]
    public async Task BillCuaDon_MoiBillMotDong_KhongCoTrang100_LocDauSoDu_HasDeposit_PhanTrang()
    {
        var request = _rig.Request(FolioRig.Owner);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 100_000m, page: 1);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CardService, -150_000m, page: 1, nature: 1, paymentKind: 1);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 20_000m, page: 2);
        _rig.SeedTransaction(_rig.Reservation, null, _rig.WaterService, 7_000m, page: 1, dateSystem: "2026-11-21 00:00:00");
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 9_999m, page: 100);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CardService, -20_000m, page: 2, nature: 1, paymentKind: 0);
        var (otherOrder, otherRoom) = _rig.SeedOtherBooking(1, "BK-2");
        _rig.SeedTransaction(otherOrder, otherRoom, _rig.WaterService, 1_000m);
        var (foreignOrder, foreignRoom) = _rig.SeedOtherBooking(2, "BK-H2");
        var foreignService = _rig.SeedService(_rig.RevenueType, "H2", "Dịch vụ H2", hotelId: 2);
        _rig.SeedTransaction(foreignOrder, foreignRoom, foreignService, 3_000m, hotelId: 2);

        var both = await request.BalanceView.GetBillsAsync(new FolioBillQuery([_rig.Reservation, otherOrder, foreignOrder]));
        var negative = await request.BalanceView.GetBillsAsync(new FolioBillQuery([_rig.Reservation], "Negative"));
        var nonZero = await request.BalanceView.GetBillsAsync(new FolioBillQuery([_rig.Reservation], "NonZero"));
        var paged = await request.BalanceView.GetBillsAsync(new FolioBillQuery([_rig.Reservation], null, 2, 2));
        var empty = await request.BalanceView.GetBillsAsync(new FolioBillQuery([]));
        var tooMany = await request.BalanceView.GetBillsAsync(new FolioBillQuery(Enumerable.Range(1, 101).ToList()));

        both.Items.Select(x => (x.ReservationId, x.FolioReservationRoomId, x.Page, x.Balance)).Should().Equal(
            [(_rig.Reservation, (int?)null, 1, 7_000m), (_rig.Reservation, _rig.Room, 1, -50_000m), (_rig.Reservation, _rig.Room, 2, 0m), (otherOrder, otherRoom, 1, 1_000m)],
            "mỗi bill MỘT dòng, không trang 100, không đơn khách sạn khác");
        both.Items.Single(x => x.Page == 1 && x.FolioReservationRoomId == _rig.Room).HasDeposit.Should().BeTrue("bill có Deposit hiệu lực");
        both.Items.Single(x => x.Page == 2).HasDeposit.Should().BeFalse();
        both.Items.Single(x => x.Page == 1 && x.FolioReservationRoomId == _rig.Room).Count.Should().Be(2);
        negative.Items.Select(x => x.Balance).Should().Equal([-50_000m]);
        nonZero.Items.Select(x => x.Balance).Should().Equal([7_000m, -50_000m], "bill bằng 0 bị loại");
        (paged.Items.Count, paged.Total).Should().Be((1, 3));
        empty.IsAccepted.Should().BeFalse();
        empty.ErrorMessage.Should().Be("Danh sách đơn không được rỗng");
        tooMany.ErrorMessage.Should().Be("Danh sách đơn tối đa 100 mã");
    }

    // ───────────── VW-06 theo phòng-đơn · tiền phòng ─────────────

    private int SeedRoomFee(int room, string date, string binding = "ROOM_DAY", int page = 1, byte? postMode = null, string created = "2026-01-01 00:00:00")
        => _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 500_000m, dateSystem: date + " 00:00:00", useRoom: room, bindingCode: binding, page: page, postMode: postMode, createdDate: created);

    [Fact]
    public void DemThieuTienPhong_DemTuNgayNhanDenTruocNgayTraVaKhongSauNgayHeThong_DemDuoc_MienGiaChotKhong_DemBiCat()
    {
        var checkIn = new DateTime(2026, 11, 19, 14, 0, 0);
        var checkout = new DateTime(2026, 11, 22, 12, 0, 0);
        var today = new DateTime(2026, 11, 21);
        ISet<DateTime> None() => new HashSet<DateTime>();

        FolioRules.MissingNights(checkIn, checkout, today, false, None(), None()).Should().Equal([new DateTime(2026, 11, 19), new DateTime(2026, 11, 20), new DateTime(2026, 11, 21)], "đêm của ngày hệ thống VẪN đòi");
        FolioRules.MissingNights(checkIn, checkout, today, false, new HashSet<DateTime> { new(2026, 11, 19) }, new HashSet<DateTime> { new(2026, 11, 20) }).Should().Equal([new DateTime(2026, 11, 21)]);
        FolioRules.MissingNights(checkIn, new DateTime(2026, 11, 21, 12, 0, 0), today, false, None(), None()).Should().Equal([new DateTime(2026, 11, 19), new DateTime(2026, 11, 20)], "đêm KHÔNG nhỏ hơn ngày trả thì không đòi");
        FolioRules.MissingNights(checkIn, checkout, new DateTime(2026, 11, 19), false, None(), None()).Should().Equal([new DateTime(2026, 11, 19)], "đêm sau ngày hệ thống chưa đòi");
        FolioRules.MissingNights(checkIn, checkout, today, true, None(), None()).Should().BeEmpty("ra trong ngày nhận phòng (0 đêm)");
    }

    [Fact]
    public async Task TienPhongThueNgay_DaCoGiaoDichGocHieuLuc_HuyThiThieu_DongBoSungF0808KhongBuDem_GiaChotKhongVaDemBiCatDuocMien()
    {
        // Phòng-đơn của giàn: nhận 21/11 14:00, trả 23/11 12:00; ngày hệ thống 21/11 ⇒ chỉ đêm 21/11 đòi.
        var request = _rig.Request(FolioRig.Owner);
        var missing = await request.BalanceView.GetRoomFactsAsync(_rig.Room);
        var cancelledFee = SeedRoomFee(_rig.Room, "2026-11-21", page: 100);
        var stillMissing = await request.BalanceView.GetRoomFactsAsync(_rig.Room);
        SeedRoomFee(_rig.Room, "2026-11-21", postMode: 1);   // dòng bổ sung F-08-08 KHÔNG bù đêm thiếu
        var bonus = await request.BalanceView.GetRoomFactsAsync(_rig.Room);
        SeedRoomFee(_rig.Room, "2026-11-21");
        var paid = await request.BalanceView.GetRoomFactsAsync(_rig.Room);
        _rig.Base.Execute($"DELETE FROM \"Transaction\" WHERE BindingCode = 'ROOM_DAY'");
        _rig.Base.SeedRaw("ReservationRoomPrice", ("ReservationRoomId", _rig.Room), ("HotelId", 1), ("Date", "2026-11-21 00:00:00"), ("Price", "0.0"), ("IsEffective", 1), ("Status", 3), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var zeroPrice = await request.BalanceView.GetRoomFactsAsync(_rig.Room);
        _rig.Base.Execute("UPDATE \"ReservationRoomPrice\" SET Price = '300000.0', IsEffective = 0");
        var cut = await request.BalanceView.GetRoomFactsAsync(_rig.Room);
        _rig.Base.Execute("UPDATE \"ReservationRoomPrice\" SET IsEffective = 1");
        var priced = await request.BalanceView.GetRoomFactsAsync(_rig.Room);

        missing!.RoomFeeEnough.Should().BeFalse();
        missing.MissingNights.Should().Equal([FolioRig.Today]);
        stillMissing!.RoomFeeEnough.Should().BeFalse("giao dịch tiền phòng đã huỷ (trang 100) ⇒ THIẾU");
        bonus!.RoomFeeEnough.Should().BeFalse("dòng bổ sung PostMode 1 không thay tiền phòng của đêm");
        paid!.RoomFeeEnough.Should().BeTrue();
        (paid.EffectiveCount, paid.HasHourOrSurcharge).Should().Be((2, false));
        zeroPrice!.RoomFeeEnough.Should().BeTrue("giá chốt của đêm bằng 0");
        cut!.RoomFeeEnough.Should().BeTrue("đêm bị cắt (giá chốt không còn hiệu lực) không đòi tiền phòng");
        priced!.RoomFeeEnough.Should().BeFalse("đêm còn hiệu lực, giá > 0, chưa có tiền phòng");
        cancelledFee.Should().BeGreaterThan(0);
        (await request.BalanceView.GetRoomFactsAsync(999_999)).Should().BeNull();
        (await request.BalanceView.GetRoomFactsAsync(_rig.Room, sameDayCheckout: true))!.RoomFeeEnough.Should().BeTrue("ra trong ngày nhận phòng (0 đêm)");
    }

    [Fact]
    public async Task TienPhongThueGio_CanROOM_HOURGhiSauGioNhanThuc_VaCacSoGioPhuPhi()
    {
        var request = _rig.Request(FolioRig.Owner);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET RentalType = 1, ActualCheckInTime = '2026-11-21 15:00:00' WHERE Id = {_rig.Room}");
        SeedRoomFee(_rig.Room, "2026-11-21", "ROOM_HOUR", created: "2026-11-21 14:00:00");   // ghi TRƯỚC giờ nhận thực
        var before = await request.BalanceView.GetRoomFactsAsync(_rig.Room);
        _rig.Base.Execute("UPDATE \"Transaction\" SET ChargedToTime = '2026-11-21 18:00:00' WHERE BindingCode = 'ROOM_HOUR'");
        SeedRoomFee(_rig.Room, "2026-11-22", "ROOM_HOUR", created: "2026-11-21 16:00:00");   // khác ngày hệ thống: CSDL cấm hai dòng cùng phòng-đơn, ngày, mã (UX_Transaction_UseReservationRoomId_DateSystem_BindingCode)
        SeedRoomFee(_rig.Room, "2026-11-21", "EAL_OUT", created: "2026-11-21 17:00:00");
        _rig.Base.Execute("UPDATE \"Transaction\" SET ChargedToTime = '2026-11-21 19:30:00' WHERE BindingCode = 'EAL_OUT'");
        var after = await request.BalanceView.GetRoomFactsAsync(_rig.Room);

        before!.RoomFeeEnough.Should().BeFalse("ROOM_HOUR ghi trước giờ nhận thực không tính");
        after!.RoomFeeEnough.Should().BeTrue();
        (after.RoomHourTotal, after.HasHourOrSurcharge, after.HasEalOut, after.EffectiveCount).Should().Be((1_000_000m, true, true, 3));
        after.ChargedToTime.Should().Be(new DateTime(2026, 11, 21, 19, 30, 0));
        after.AllowManualHourPrice.Should().BeFalse("chưa có dòng FolioSetting ⇒ tắt");
        _rig.Base.SeedRaw("FolioSetting", ("HotelId", 1), ("MaxPage", 6), ("MaxQuantity", "100.0"), ("AllowManualHourPrice", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        (await request.BalanceView.GetRoomFactsAsync(_rig.Room))!.AllowManualHourPrice.Should().BeTrue();
    }

    // ───────────── GATE-03 / GATE-04 ─────────────

    private async Task PayRoomFeeAsync() => await Task.FromResult(SeedRoomFee(_rig.Room, "2026-11-21"));

    [Fact]
    public async Task Gate03_MoiBillKhacKhongLaMotVuongChan_FolioKhongBillHoacBillBangKhongHopLe_KhongDuTienPhong_THIEU_TIEN_PHONG()
    {
        var request = _rig.Request(FolioRig.Owner);
        var other = _rig.SeedRoom(_rig.Reservation);   // còn phòng khác đang ở ⇒ phòng kiểm KHÔNG là phòng cuối
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 20_000m, page: 1);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, -20_000m, page: 2);
        _rig.SeedTransaction(_rig.Reservation, null, _rig.WaterService, 7_000m);   // MAIN còn nợ nhưng chưa phải phòng cuối

        var noFee = await request.Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(_rig.Reservation, _rig.Room));
        await PayRoomFeeAsync();
        var feePaid = await request.Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(_rig.Reservation, _rig.Room));
        var otherRoomFolio = await request.Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(_rig.Reservation, other));

        noFee.Select(x => x.Code).Should().Equal(["THIEU_TIEN_PHONG", "SO_DU_BILL", "SO_DU_BILL"]);
        noFee[0].Message.Should().Be("Chưa POS giao dịch vụ tiền phòng theo ngày/giờ");
        noFee[0].Level.Should().Be(FolioGateLevel.Block);
        noFee[1].Message.Should().Be($"Trang 1 của Folio phòng chưa xếp còn nợ 20.000");
        noFee[2].Message.Should().Be($"Trang 2 của Folio phòng chưa xếp thừa 20.000", "số dư có dấu; tổng Folio bằng 0 vẫn vướng vì kiểm theo TỪNG bill");
        (noFee[1].FolioReservationRoomId, noFee[1].Page, noFee[1].Balance).Should().Be((_rig.Room, 1, 20_000m));
        feePaid.Select(x => x.Code).Should().Equal(["SO_DU_BILL", "SO_DU_BILL", "LECH_THANH_TOAN_PHONG"], "tiền phòng ghi 500,000 vào bill trang 1 ⇒ hai bill khác 0 (trang 1 còn 520,000; trang 2 −20,000) và phòng chưa được trả (#148)");
        otherRoomFolio.Where(x => x.Code == "SO_DU_BILL").Should().BeEmpty("Folio của phòng khác chưa có giao dịch ⇒ hợp lệ; MAIN chưa bị kiểm vì chưa phải phòng cuối");
    }

    [Fact]
    public async Task Gate03_PhongCuoiCuaDon_MoiBillCuaMoiFolioConLaiKeCaMainPhaiBangKhong()
    {
        var request = _rig.Request(FolioRig.Owner);
        await PayRoomFeeAsync();
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CardService, -500_000m, nature: 1, paymentKind: 0, useRoom: _rig.Room);   // bill phòng về 0
        var closedRoom = _rig.SeedRoom(_rig.Reservation, status: 4);
        _rig.SeedTransaction(_rig.Reservation, closedRoom, _rig.WaterService, 3_000m);   // Folio phòng đã Checkout còn dư
        _rig.SeedTransaction(_rig.Reservation, null, _rig.WaterService, 7_000m);         // MAIN còn dư

        var last = await request.Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(_rig.Reservation, _rig.Room));
        var stillOpen = _rig.SeedRoom(_rig.Reservation, status: 1);   // thêm một phòng Booked ⇒ không còn là phòng cuối
        var notLast = await request.Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(_rig.Reservation, _rig.Room));

        last.Select(x => x.Message).Should().Equal([$"Trang 1 của sổ quỹ chung còn nợ 7.000", $"Trang 1 của Folio phòng chưa xếp còn nợ 3.000"], "sổ quỹ chung đứng trước");
        notLast.Should().BeEmpty("còn phòng Booked ⇒ không kiểm Folio khác");
        stillOpen.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Gate03_ThuKhongDinhPhong_MoiFolioBangKhongVanChan_PhongConThieu()
    {
        var request = _rig.Request(FolioRig.Owner);
        await PayRoomFeeAsync();
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CardService, -500_000m, nature: 1, paymentKind: 0);   // thu KHÔNG đính phòng (như ở sổ quỹ chung): Folio về 0 nhưng phòng chưa được trả

        var issues = await request.Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(_rig.Reservation, _rig.Room));

        var only = issues.Should().ContainSingle().Which;
        (only.Code, only.Level).Should().Be(("LECH_THANH_TOAN_PHONG", FolioGateLevel.Block));
        only.Message.Should().Be("Phòng còn nợ 500.000 (Tiền DV 500.000, đã thanh toán cho phòng này 0). Cách gỡ: thu thêm và chọn «Trả cho phòng» là phòng này, hoặc dùng «Chia cho các phòng» với khoản đã thu");
    }

    [Fact]
    public async Task Gate03_TinhTheoPhongDinhKhongTheoFolio_ThuTrenFolioKhacVanDat_ThuThuaThiChan()
    {
        var request = _rig.Request(FolioRig.Owner);
        var other = _rig.SeedRoom(_rig.Reservation);
        // tiền phòng của _rig.Room đẩy sang Folio phòng khác và trả ở đó, khoản thu đính ĐÚNG phòng ⇒ đạt
        _rig.SeedTransaction(_rig.Reservation, other, _rig.WaterService, 500_000m, dateSystem: "2026-11-21 00:00:00", useRoom: _rig.Room, bindingCode: "ROOM_DAY");
        _rig.SeedTransaction(_rig.Reservation, other, _rig.CardService, -500_000m, nature: 1, paymentKind: 0, useRoom: _rig.Room);
        var paidElsewhere = await request.Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(_rig.Reservation, _rig.Room));
        var payer = await request.Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(_rig.Reservation, other));

        _rig.SeedTransaction(_rig.Reservation, other, _rig.WaterService, 50_000m);   // phí không đính phòng nào
        _rig.SeedTransaction(_rig.Reservation, other, _rig.CardService, -50_000m, nature: 1, paymentKind: 0, useRoom: _rig.Room);
        var over = await request.Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(_rig.Reservation, _rig.Room));

        paidElsewhere.Should().BeEmpty("khoản thu đính phòng này, dù ghi ở Folio khác");
        payer.Should().NotContain(x => x.Code == "LECH_THANH_TOAN_PHONG", "phòng trả hộ không mang số của phòng được trả");
        over.Should().ContainSingle(x => x.Code == "LECH_THANH_TOAN_PHONG").Which.Message
            .Should().Be("Phòng thừa 50.000 (Tiền DV 500.000, đã thanh toán cho phòng này 550.000). Cách gỡ: hoàn tiền và chọn «Trả cho phòng» là phòng này, hoặc dùng «Chia cho các phòng» với khoản đã thu");
    }

    [Fact]
    public async Task Gate03_CanhBaoVeMuon_ChiKhiDaGanEAL_OUT_ChuaCoPhuPhi_QuaGioChuanCongAnHan()
    {
        var request = _rig.Request(FolioRig.Owner);
        await PayRoomFeeAsync();
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CardService, -500_000m, nature: 1, paymentKind: 0, useRoom: _rig.Room);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET StdCheckOutTime = '12:00:00' WHERE Id = {_rig.Room}");
        _rig.Base.Execute("UPDATE \"Hotel\" SET MinutesBlock = 10 WHERE Id = 1");
        var late = new DateTime(2026, 11, 23, 12, 30, 0);

        var unassigned = await request.Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(_rig.Reservation, _rig.Room, ActualCheckoutTime: late));
        var ealOut = _rig.SeedService(_rig.RevenueType, "EALOUT", "Phụ phí về muộn", price: 100_000m, binding: "EAL_OUT");
        var warned = await request.Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(_rig.Reservation, _rig.Room, ActualCheckoutTime: late));
        var withinGrace = await request.Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(_rig.Reservation, _rig.Room, ActualCheckoutTime: new DateTime(2026, 11, 23, 12, 10, 0)));
        var noTime = await request.Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(_rig.Reservation, _rig.Room));
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, ealOut, 100_000m, useRoom: _rig.Room, bindingCode: "EAL_OUT", page: 3);
        var charged = await request.Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(_rig.Reservation, _rig.Room, ActualCheckoutTime: late));

        unassigned.Should().BeEmpty("khách sạn chưa gán EAL_OUT");
        warned.Should().ContainSingle(x => x.Code == "THIEU_PHU_PHI_EAL_OUT").Which.Level.Should().Be(FolioGateLevel.Warn);
        warned.Single(x => x.Code == "THIEU_PHU_PHI_EAL_OUT").Message.Should().Be("Giờ trả thực 12:30 muộn hơn giờ chuẩn 12:00 30 phút, chưa có phụ phí về muộn");
        withinGrace.Should().BeEmpty("trong ân hạn MinutesBlock");
        noTime.Should().BeEmpty("chủ cổng chưa truyền giờ rời thực ⇒ bỏ kiểm");
        charged.Select(x => x.Code).Should().NotContain("THIEU_PHU_PHI_EAL_OUT", "đã có EAL_OUT hiệu lực");
    }

    /// <summary>R-08-09-36 (dev 2026-12-31): chỉ nhắc phụ phí về muộn khi ngày trả đã tới, đúng điều kiện ghi được <c>EAL_OUT</c> (R-08-06-8). So theo NGÀY HỆ THỐNG, không theo ngày của giờ rời thực.</summary>
    [Fact]
    public async Task Gate03_CanhBaoVeMuon_ChuaToiNgayTra_KhongNhac_SoTheoNgayHeThong()
    {
        var request = _rig.Request(FolioRig.Owner);
        await PayRoomFeeAsync();
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CardService, -500_000m, nature: 1, paymentKind: 0, useRoom: _rig.Room);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET StdCheckOutTime = '12:00:00' WHERE Id = {_rig.Room}");
        _rig.Base.Execute("UPDATE \"Hotel\" SET MinutesBlock = 10 WHERE Id = 1");
        _rig.SeedService(_rig.RevenueType, "EALOUT", "Phụ phí về muộn", price: 100_000m, binding: "EAL_OUT");
        var departure = FolioRig.Today.AddDays(2);   // ngày trả của phòng-đơn gieo sẵn
        async Task<IEnumerable<string>> Codes(DateTime? systemDate, DateTime actual)
            => (await request.Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(_rig.Reservation, _rig.Room, ActualCheckoutTime: actual, SystemDate: systemDate))).Select(x => x.Code);

        (await Codes(departure.AddDays(-1), departure.AddDays(-1).AddHours(16))).Should().BeEmpty("rời trước ngày trả một ngày: Folio không cho ghi EAL_OUT nên không được đòi");
        (await Codes(departure, departure.AddHours(16))).Should().Equal("THIEU_PHU_PHI_EAL_OUT");
        (await Codes(departure, departure.AddDays(-1).AddHours(16))).Should().Equal(["THIEU_PHU_PHI_EAL_OUT"], "đồng hồ chưa tới ngày hệ thống: vẫn là ngày trả nên vẫn nhắc");
        (await Codes(null, departure.AddDays(-1).AddHours(16))).Should().BeEmpty("không truyền ngày hệ thống ⇒ lấy ngày của giờ rời thực");
    }

    [Fact]
    public async Task Gate03_PhongDonKhacKhachSanHoacKhacDon_NOT_FOUND_Chan()
    {
        var (foreignOrder, foreignRoom) = _rig.SeedOtherBooking(2, "BK-H2");
        var (_, otherRoom) = _rig.SeedOtherBooking(1, "BK-2");
        var request = _rig.Request(FolioRig.Owner);

        var foreign = await request.Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(foreignOrder, foreignRoom));
        var otherOrder = await request.Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(_rig.Reservation, otherRoom));
        var foreignCancel = await request.Gate.CheckCancelAsync(new FolioCancelGateRequest(foreignOrder, [foreignRoom]));

        foreach (var issues in new[] { foreign, otherOrder, foreignCancel })
            issues.Should().ContainSingle().Which.Code.Should().Be("NOT_FOUND");
    }

    [Fact]
    public async Task Gate04_MoiBillCuaPhongDuocChonBangKhong_PhongCuoiThiMoiBillCuaMoiFolioKeCaMain()
    {
        var request = _rig.Request(FolioRig.Owner);
        var second = _rig.SeedRoom(_rig.Reservation);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 10_000m);
        _rig.SeedTransaction(_rig.Reservation, second, _rig.WaterService, 5_000m);
        _rig.SeedTransaction(_rig.Reservation, null, _rig.WaterService, 2_000m);

        var onlyFirst = await request.Gate.CheckCancelAsync(new FolioCancelGateRequest(_rig.Reservation, [_rig.Room]));
        var both = await request.Gate.CheckCancelAsync(new FolioCancelGateRequest(_rig.Reservation, [_rig.Room, second]));
        var none = await request.Gate.CheckCancelAsync(new FolioCancelGateRequest(_rig.Reservation, []));

        onlyFirst.Select(x => x.Message).Should().Equal([$"Trang 1 của Folio phòng chưa xếp còn nợ 10.000"], "còn phòng đang ở ⇒ chỉ kiểm bill của phòng được chọn");
        both.Select(x => x.Message).Should().Equal([$"Trang 1 của Folio phòng chưa xếp còn nợ 10.000", $"Trang 1 của Folio phòng chưa xếp còn nợ 5.000", "Trang 1 của sổ quỹ chung còn nợ 2.000"], "phòng cuối ⇒ cả MAIN");
        both.Should().OnlyContain(x => x.Code == "SO_DU_BILL" && x.Level == FolioGateLevel.Block);
        none.Should().ContainSingle().Which.Code.Should().Be("NOT_FOUND");
    }

    // ───────────── M24 · khối Điều kiện trả phòng ─────────────

    [Fact]
    public async Task KhoiDieuKienTraPhong_PhongDangO_ChayGate03_PhongBooked_ChayGate04_NhomCuoiVaMainKhongApDung()
    {
        var booked = _rig.SeedRoom(_rig.Reservation, status: 1);
        var closed = _rig.SeedRoom(_rig.Reservation, status: 4);
        var request = _rig.Request(FolioRig.Owner);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 20_000m);
        _rig.SeedTransaction(_rig.Reservation, booked, _rig.WaterService, 8_000m);

        var checkin = await request.Service.CheckoutCondition(new FolioCheckoutConditionQuery { ReservationId = _rig.Reservation, FolioKey = _rig.Room });
        var bookedRoom = await request.Service.CheckoutCondition(new FolioCheckoutConditionQuery { ReservationId = _rig.Reservation, FolioKey = booked });
        var closedRoom = await request.Service.CheckoutCondition(new FolioCheckoutConditionQuery { ReservationId = _rig.Reservation, FolioKey = closed });
        var main = await request.Service.CheckoutCondition(new FolioCheckoutConditionQuery { ReservationId = _rig.Reservation, FolioKey = 0 });

        var dto = checkin.Data;
        (dto.Applicable, dto.Gate, dto.RoomFeeEnough, dto.HasBlock, dto.OrderBalance).Should().Be((true, "GATE-03", false, true, 28_000m));
        dto.Issues.Select(x => x.Code).Should().Equal(["THIEU_TIEN_PHONG", "SO_DU_BILL"]);
        dto.Issues[0].Level.Should().Be("Block");
        dto.Bills.Select(x => (x.Page, x.Balance)).Should().Equal([(1, 20_000m)]);
        dto.MissingNights.Should().Equal([FolioRig.Today]);
        (bookedRoom.Data.Applicable, bookedRoom.Data.Gate, bookedRoom.Data.RoomFeeEnough).Should().Be((true, "GATE-04", true));
        bookedRoom.Data.Issues.Select(x => x.Message).Should().Equal([$"Trang 1 của Folio phòng chưa xếp còn nợ 8.000"]);
        closedRoom.Data.Applicable.Should().BeFalse();
        closedRoom.Data.NotApplicableReason.Should().NotBeNullOrEmpty();
        main.Data.Applicable.Should().BeFalse();
        await Task.CompletedTask;
    }

    [Fact]
    public async Task KhoiDieuKienTraPhong_DonHoacPhongKhacKhachSan_DuLieuKhongTonTai_VaDatKhiDuDieuKien()
    {
        var (foreignOrder, foreignRoom) = _rig.SeedOtherBooking(2, "BK-H2");
        var (_, otherRoom) = _rig.SeedOtherBooking(1, "BK-2");
        var request = _rig.Request(FolioRig.Owner);
        await PayRoomFeeAsync();
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CardService, -500_000m, nature: 1, paymentKind: 0, useRoom: _rig.Room);

        var foreign = await request.Service.CheckoutCondition(new FolioCheckoutConditionQuery { ReservationId = foreignOrder, FolioKey = foreignRoom });
        var otherOrder = await request.Service.CheckoutCondition(new FolioCheckoutConditionQuery { ReservationId = _rig.Reservation, FolioKey = otherRoom });
        var ok = await request.Service.CheckoutCondition(new FolioCheckoutConditionQuery { ReservationId = _rig.Reservation, FolioKey = _rig.Room });

        foreign.Status.Should().BeFalse();
        foreign.Message.Should().Be("Dữ liệu không tồn tại");
        otherOrder.Status.Should().BeFalse();
        ok.Data.Issues.Should().BeEmpty("đủ tiền phòng, mọi bill bằng 0, phòng cuối và MAIN trống");
        ok.Data.HasBlock.Should().BeFalse();
    }
}
