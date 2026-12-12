using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using Entity = App.Modules.PMS.Domain.Transaction;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀNH VI chuyển trang / chuyển Folio (K17, F-08-05; ĐỢT 2 · A-111): chỉ đổi vị trí (phiếu thu đổi luôn phòng được tính tiền — R-08-05-37), nguyên tử, GATE-07 từng giao dịch, kiểm dấu bill bị chạm (D89), tổng Balance không đổi, ca và số tiền mặt không đổi, cô lập khách sạn / đơn, RequestId, khoá.
/// Mỗi nhánh có ĐỘT BIẾN (bỏ kiểm ⇒ đỏ) — danh sách ở báo cáo của lượt.
/// </summary>
public sealed class FolioMoveTests : IDisposable
{
    private readonly FolioRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private static async Task<Entity> RowAsync(FolioRequest request, int id) => (await request.RowsAsync()).Single(x => x.Id == id);

    [Fact]
    public async Task ChuyenTrang_DoiDungHaiCot_TongBalanceVaMoiCotTienKhongDoi_NhatKyMotDongMoiTruongDoi()
    {
        var request = _rig.Request(FolioRig.Owner);
        var first = await _rig.PostAsync(request, _rig.WaterService, 2m, "s1");
        var second = await _rig.PostAsync(request, _rig.WaterService, 1m, "s2");
        var before = (await request.RowsAsync()).ToDictionary(x => x.Id);

        var response = await request.Service.MoveTransaction(_rig.Move("m-1", "page", 2, null, first, second));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var after = (await request.RowsAsync()).ToDictionary(x => x.Id);
        foreach (var id in new[] { first, second })
        {
            after[id].Page.Should().Be(2);
            after[id].FolioReservationRoomId.Should().Be(_rig.Room);
            // MỌI cột khác KHÔNG đổi (R-08-05-2): so từng cột tiền, dịch vụ, ngày, ca.
            (after[id].Total, after[id].Price, after[id].Quantity, after[id].TotalTax, after[id].ServiceId, after[id].DateSystem, after[id].ShiftId, after[id].UseReservationRoomId, after[id].HasRealCash, after[id].CreatedDate)
                .Should().Be((before[id].Total, before[id].Price, before[id].Quantity, before[id].TotalTax, before[id].ServiceId, before[id].DateSystem, before[id].ShiftId, before[id].UseReservationRoomId, before[id].HasRealCash, before[id].CreatedDate));
        }

        after.Count.Should().Be(2, "không sinh giao dịch mới");
        response.Data.BillBalance.Should().Be(60_000m, "bill đích (Folio phòng, trang 2) nhận đúng tổng Total đã chuyển");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action = 'MoveTransaction'").Should().Be(1, "MỘT dòng thao tác mỗi lệnh");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action = 'Page: 1 → 2'").Should().Be(2, "một dòng mỗi giao dịch mỗi trường đổi");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'FolioReservationRoomId%'").Should().Be(0, "chuyển trang không đổi Folio");
        var bills = await request.Service.SearchBills(new FolioBillSearchCommand { ReservationId = _rig.Reservation });
        bills.Data.Select(x => (x.Page, x.Balance)).Should().Equal([(2, 60_000m)], "bill trang 1 hết giao dịch; tổng đơn vẫn 60,000");
    }

    [Fact]
    public async Task ChuyenFolio_SangSoQuyChungVaPhongKhac_SoDuHaiFolioDoiDung_VeLaiVeBanDau()
    {
        var otherRoom = _rig.SeedRoom(_rig.Reservation);
        var request = _rig.Request(FolioRig.Owner);
        var id = await _rig.PostAsync(request, _rig.WaterService, 3m, "s1");

        (await request.Service.MoveTransaction(_rig.Move("a", "folio", null, 0, id))).Status.Should().BeTrue();
        var main = await RowAsync(request, id);
        (await request.Service.MoveTransaction(_rig.Move("b", "folio", 2, otherRoom, id))).Status.Should().BeTrue();
        var other = await RowAsync(request, id);
        (await request.Service.MoveTransaction(_rig.Move("c", "folio", 1, _rig.Room, id))).Status.Should().BeTrue();
        var back = await RowAsync(request, id);

        (main.FolioReservationRoomId, main.Page).Should().Be((null, 1), "MAIN, giữ trang hiện tại khi không nêu trang đích");
        (other.FolioReservationRoomId, other.Page).Should().Be((otherRoom, 2));
        (back.FolioReservationRoomId, back.Page, back.Total).Should().Be((_rig.Room, 1, 60_000m), "A→B→C→A: Balance từng Folio trở về giá trị ban đầu (R-08-05-11)");
        (await request.Service.GetFolio(new FolioOverviewQuery { ReservationId = _rig.Reservation })).Data.TotalBalance.Should().Be(60_000m);
    }

    [Fact]
    public async Task ChuyenFolio_TienThanhToanTinhChoPhongDich_DichVuGiuPhongDaDung_VeSoChungThiKhongPhongNao()
    {
        var other = _rig.SeedRoom(_rig.Reservation);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET RoomId = 501 WHERE Id = {other}");
        var request = _rig.Request(FolioRig.Owner);
        var command = _rig.Service(_rig.WaterService, 1m, "s1");
        command.UseReservationRoomId = _rig.Room;   // dịch vụ do phòng chính dùng
        var service = (await request.Service.PostService(command)).Data.TransactionIds.Single();
        var paid = (await request.Service.PostPayment(_rig.Payment(_rig.CardService, 50_000m, folioRoom: null, requestId: "p"))).Data.TransactionIds.Single();
        (await RowAsync(request, paid)).UseReservationRoomId.Should().BeNull("thu ở sổ quỹ chung chưa tính cho phòng nào");

        (await request.Service.MoveTransaction(_rig.Move("a", "folio", 1, other, paid))).Status.Should().BeTrue();
        var inRoom = await RowAsync(request, paid);
        (inRoom.UseReservationRoomId, inRoom.RoomId, inRoom.Total).Should().Be((other, 501, -50_000m));
        (await request.BalanceView.GetOrderBalanceAsync(_rig.Reservation))!.RoomMoney[other].Paid.Should().Be(-50_000m, "đơn đặt phòng và cổng trả phòng thấy tiền của phòng đích");

        (await request.Service.MoveTransaction(_rig.Move("b", "folio", 1, 0, paid))).Status.Should().BeTrue();
        var back = await RowAsync(request, paid);
        (back.UseReservationRoomId, back.RoomId).Should().Be(((int?)null, (int?)null));

        (await request.Service.MoveTransaction(_rig.Move("c", "folio", 1, other, service))).Status.Should().BeTrue();
        (await RowAsync(request, service)).UseReservationRoomId.Should().Be(_rig.Room, "dịch vụ giữ phòng đã dùng, chỉ đổi Folio chịu ghi");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'UseReservationRoomId%'").Should().Be(2, "ghi nhật ký hai lần đổi phòng của phiếu thu");
    }

    [Theory]
    [InlineData(1)]     // trùng trang nguồn
    [InlineData(0)]     // ngoài khoảng
    [InlineData(7)]     // > CF-08 (mặc định 6)
    [InlineData(100)]   // trang HUỶ
    public async Task ChuyenTrang_TrangDichKhongHopLe_PAGE_INVALID_KhongDoiGi(int target)
    {
        var request = _rig.Request(FolioRig.Owner);
        var id = await _rig.PostAsync(request, _rig.WaterService, 1m, "s1");

        var response = await request.Service.MoveTransaction(_rig.Move("m-1", "page", target, null, id));

        await _rig.AssertRejectedAsync(request, response, "PAGE_INVALID", 1);
        response.Message.Should().Be("Trang đích không hợp lệ");
        (await RowAsync(request, id)).Page.Should().Be(1);
    }

    [Fact]
    public async Task ChuyenFolio_DichTrungNguon_HoacThuocDonKhac_FOLIO_INVALID_VaKhachSanKhac_HOTEL_MISMATCH()
    {
        var (otherOrder, otherOrderRoom) = _rig.SeedOtherBooking(1, "BK-2");
        var (_, foreignRoom) = _rig.SeedOtherBooking(2, "BK-H2");
        var request = _rig.Request(FolioRig.Owner);
        var id = await _rig.PostAsync(request, _rig.WaterService, 1m, "s1");

        var same = await request.Service.MoveTransaction(_rig.Move("a", "folio", 1, _rig.Room, id));
        var otherOrderFolio = await request.Service.MoveTransaction(_rig.Move("b", "folio", 1, otherOrderRoom, id));
        var foreign = await request.Service.MoveTransaction(_rig.Move("c", "folio", 1, foreignRoom, id));

        await _rig.AssertRejectedAsync(request, same, "FOLIO_INVALID", 1);
        same.Message.Should().Be("Folio đích không hợp lệ");
        await _rig.AssertRejectedAsync(request, otherOrderFolio, "FOLIO_INVALID", 1);
        await _rig.AssertRejectedAsync(request, foreign, "HOTEL_MISMATCH", 1);
        otherOrder.Should().BeGreaterThan(0);
        (await RowAsync(request, id)).FolioReservationRoomId.Should().Be(_rig.Room);
    }

    [Fact]
    public async Task Chuyen_FolioNguonHoacDichDaDongSo_FOLIO_CLOSED_KemTrangThaiPhong()
    {
        var closedRoom = _rig.SeedRoom(_rig.Reservation, status: 4);   // Checkout
        var request = _rig.Request(FolioRig.Owner);
        var id = await _rig.PostAsync(request, _rig.WaterService, 1m, "s1");
        var onClosed = _rig.SeedTransaction(_rig.Reservation, closedRoom, _rig.WaterService, 5_000m);
        var rowsBefore = _rig.Transactions();

        var toClosed = await request.Service.MoveTransaction(_rig.Move("a", "folio", 1, closedRoom, id));
        var fromClosed = await request.Service.MoveTransaction(_rig.Move("b", "page", 2, null, onClosed));

        await _rig.AssertRejectedAsync(request, toClosed, "FOLIO_CLOSED", rowsBefore);
        toClosed.Message.Should().Contain("trạng thái phòng CHECKOUT không thể cập nhật");
        fromClosed.Data.ResultCode.Should().Be("FOLIO_CLOSED", "Folio NGUỒN đã đóng sổ cũng bị chặn");
        (await RowAsync(request, id)).FolioReservationRoomId.Should().Be(_rig.Room);
        (await RowAsync(request, onClosed)).Page.Should().Be(1);
    }

    [Fact]
    public async Task Chuyen_MotGiaoDichVuong_TuChoiCaLenh_LietKeMaVuong_GocKhacNguyenVen()
    {
        var request = _rig.Request(FolioRig.Owner);
        var good = await _rig.PostAsync(request, _rig.WaterService, 1m, "s1");
        var cancelled = await _rig.PostAsync(request, _rig.WaterService, 1m, "s2");
        (await request.Service.CancelTransaction(_rig.Cancel("c", "Sai", cancelled))).Status.Should().BeTrue();
        var rowsBefore = _rig.Transactions();

        var response = await request.Service.MoveTransaction(_rig.Move("m-1", "page", 2, null, good, cancelled));

        await _rig.AssertRejectedAsync(request, response, "NOT_EFFECTIVE", rowsBefore);
        response.Data.BlockedIds.Should().BeEquivalentTo([cancelled], "G4: trả mã giao dịch vướng");
        (await RowAsync(request, good)).Page.Should().Be(1, "một giao dịch vướng ⇒ KHÔNG chuyển giao dịch nào");
    }

    [Fact]
    public async Task Chuyen_KhacBill_KhongChonGi_QuaHaiTramGiaoDich_Va_ModeSai_BiChanKhongGhi()
    {
        var request = _rig.Request(FolioRig.Owner);
        var onPage1 = await _rig.PostAsync(request, _rig.WaterService, 1m, "s1");
        var onPage2 = await _rig.PostAsync(request, _rig.WaterService, 1m, "s2", page: 2);

        var mixed = await request.Service.MoveTransaction(_rig.Move("a", "page", 3, null, onPage1, onPage2));
        var none = await request.Service.MoveTransaction(_rig.Move("b", "page", 3, null));
        var tooMany = await request.Service.MoveTransaction(_rig.Move("c", "page", 3, null, [.. Enumerable.Range(1000, 201)]));
        var badMode = await request.Service.MoveTransaction(_rig.Move("d", "swap", 3, null, onPage1));

        mixed.Data.ResultCode.Should().Be("NOT_EFFECTIVE", "hai bill khác nhau trong một lệnh");
        none.Message.Should().Be("Bạn chưa chọn giao dịch nào");
        tooMany.Message.Should().Be("Một lệnh chuyển tối đa 200 giao dịch, bạn đã chọn 201");
        badMode.Status.Should().BeFalse();
        (await request.RowsAsync()).Select(x => x.Page).Should().Equal(1, 2);
        _rig.Requests().Should().Be(2, "từ chối KHÔNG lưu theo RequestId (chỉ hai lần ghi dịch vụ)");
    }

    [Fact]
    public async Task Chuyen_DongDieuChinh_PhaiDiCungGoc_VaGocPhaiDiCungMoiDongDieuChinh_ADJUSTMENT_PAIR()
    {
        var request = _rig.Request(FolioRig.Owner);
        var root = await _rig.PostAsync(request, _rig.WaterService, 4m, "s1");
        var adjust = await request.Service.AdjustPartial(new AdjustFolioPartialCommand
        {
            ReservationId = _rig.Reservation, TransactionIds = [root], Mode = "quantity", Quantity = 1m, Reason = "Trả lại", ExpectedDate = FolioRig.Today, RequestId = "adj",
        });
        adjust.Status.Should().BeTrue(adjust.Message + request.Errors);
        var line = adjust.Data.TransactionIds.Single();
        var rowsBefore = _rig.Transactions();

        var rootAlone = await request.Service.MoveTransaction(_rig.Move("a", "page", 2, null, root));
        var lineAlone = await request.Service.MoveTransaction(_rig.Move("b", "page", 2, null, line));
        var together = await request.Service.MoveTransaction(_rig.Move("c", "page", 2, null, root, line));

        await _rig.AssertRejectedAsync(request, rootAlone, "ADJUSTMENT_PAIR", rowsBefore);
        lineAlone.Data.ResultCode.Should().Be("ADJUSTMENT_PAIR");
        lineAlone.Message.Should().Be($"Dòng điều chỉnh phải chuyển cùng giao dịch gốc {root}");
        together.Status.Should().BeTrue(together.Message + request.Errors);
        (await request.RowsAsync()).Select(x => x.Page).Should().Equal(2, 2);
        together.Data.BillBalance.Should().Be(60_000m);
    }

    [Fact]
    public async Task Chuyen_GocDaDieuChinhSauDongSo_PostMode1_ADJUSTED_AFTER_CLOSE()
    {
        var request = _rig.Request(FolioRig.Owner);
        var root = await _rig.PostAsync(request, _rig.WaterService, 1m, "s1");
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 1_000m, page: 1, postMode: 1, referentId: root, referentType: 2);   // dòng bổ sung F-08-08 trỏ về gốc
        var rowsBefore = _rig.Transactions();

        var response = await request.Service.MoveTransaction(_rig.Move("m-1", "page", 2, null, root));

        await _rig.AssertRejectedAsync(request, response, "ADJUSTED_AFTER_CLOSE", rowsBefore);
        response.Message.Should().Contain("đã được điều chỉnh sau Check-out hoặc sau đóng ngày");
    }

    [Fact]
    public async Task Chuyen_LamBillViPhamHoanTienHoacDenBu_SIGN_RULE_ChoCaBillNguonVaDich()
    {
        var refund = _rig.SeedPaymentService("HT", 2);
        var request = _rig.Request(FolioRig.Owner);
        // Bill trang 1: Revenue 60,000 (id1) → Payment −100,000 (id2) → Refund +40,000 (id3): sau hoàn tiền bill = 0 (không dương).
        await _rig.PostAsync(request, _rig.WaterService, 3m, "s1");
        var payment = (await request.Service.PostPayment(_rig.Payment(_rig.CardService, 100_000m, requestId: "p"))).Data.TransactionIds.Single();
        var refundId = (await request.Service.PostPayment(_rig.Payment(refund, 40_000m, kind: 2, requestId: "h"))).Data.TransactionIds.Single();
        var rowsBefore = _rig.Transactions();

        var outOfBill = await request.Service.MoveTransaction(_rig.Move("a", "page", 2, null, payment));   // lấy thanh toán đi ⇒ hoàn tiền thành dương
        await _rig.PostAsync(request, _rig.WaterService, 1m, "s2", page: 2);
        var intoPositive = await request.Service.MoveTransaction(_rig.Move("b", "page", 2, null, refundId)); // đưa hoàn tiền vào bill dương

        outOfBill.Data.ResultCode.Should().Be("SIGN_RULE");
        outOfBill.Message.Should().Be($"Chuyển làm bill (Folio {_rig.Room}, trang 1) vi phạm điều kiện hoàn tiền hoặc đền bù của giao dịch {refundId}");
        await _rig.AssertRejectedAsync(request, intoPositive, "SIGN_RULE", rowsBefore + 1);
        (await request.RowsAsync()).Where(x => x.Id != rowsBefore + 1).Select(x => x.Page).Should().OnlyContain(x => x == 1, "không giao dịch nào bị chuyển");
    }

    [Fact]
    public void KiemDauBill_HoanTienKhongDuong_DenBuKhongAm_TheoThuTuId_VaChiBillBiCham()
    {
        FolioRules.FolioSignRow Row(int id, decimal total, bool refund = false, bool compensation = false, int page = 1) => new(id, 7, page, total, refund, compensation);
        (int?, int, int)? Violation(int id) => (7, 1, id);

        // Hoàn tiền: tổng các dòng có Id ≤ Id của nó phải ≤ 0.
        FolioRules.FindSignViolation([Row(1, 60_000m), Row(2, -100_000m), Row(3, 40_000m, refund: true)], [(7, 1)]).Should().BeNull("60 − 100 + 40 = 0");
        FolioRules.FindSignViolation([Row(1, 60_000m), Row(3, 40_000m, refund: true)], [(7, 1)]).Should().Be(Violation(3), "thiếu thanh toán ⇒ 100 > 0");
        // Đền bù: tổng các dòng có Id ≤ Id của nó phải ≥ 0; dòng Revenue GHI SAU không cứu được (theo Id).
        FolioRules.FindSignViolation([Row(1, 30_000m), Row(2, -50_000m, compensation: true)], [(7, 1)]).Should().Be(Violation(2));
        FolioRules.FindSignViolation([Row(2, -50_000m, compensation: true), Row(3, 80_000m)], [(7, 1)]).Should().Be(Violation(2), "Id 3 đứng SAU đền bù");
        FolioRules.FindSignViolation([Row(1, 80_000m), Row(2, -50_000m, compensation: true)], [(7, 1)]).Should().BeNull();
        FolioRules.FindSignViolation([Row(1, 50_000m), Row(2, -50_000m, compensation: true)], [(7, 1)]).Should().BeNull("đền bù đúng bằng số khách còn nợ ⇒ bill về 0, không âm");
        FolioRules.FindSignViolation([Row(3, 80_000m), Row(2, -50_000m, compensation: true)], [(7, 1)]).Should().Be(Violation(2), "xét theo Id TĂNG DẦN dù dòng được đưa vào không theo thứ tự");
        // Bill KHÔNG bị chạm thì không kiểm.
        FolioRules.FindSignViolation([Row(1, 60_000m), Row(3, 40_000m, refund: true, page: 2)], [(7, 1)]).Should().BeNull();
    }

    [Fact]
    public async Task Chuyen_GiaoDichTienMat_GiuNguyenShiftId_SoCuaCaKhongDoi()
    {
        var shift = await _rig.Shift.OpenAsync(FolioRig.Owner, 1_000_000m);
        var request = _rig.Request(FolioRig.Owner);
        var paid = (await request.Service.PostPayment(_rig.Payment(_rig.CashService, 300_000m, requestId: "pay"))).Data.TransactionIds.Single();
        var aggregateBefore = await request.Cash.AggregateAsync(shift);

        var response = await request.Service.MoveTransaction(_rig.Move("m-1", "folio", 3, 0, paid));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var row = await RowAsync(request, paid);
        (row.ShiftId, row.IsCash, row.HasRealCash, row.Total, row.Page, row.FolioReservationRoomId).Should().Be((shift, true, true, -300_000m, 3, null));
        row.UseReservationRoomId.Should().BeNull("tiền về sổ quỹ chung thì thôi tính cho phòng");
        var aggregateAfter = await request.Cash.AggregateAsync(shift);
        (aggregateAfter.CashIn, aggregateAfter.CashOut, aggregateAfter.TransactionCount).Should().Be((aggregateBefore.CashIn, aggregateBefore.CashOut, aggregateBefore.TransactionCount), "chuyển KHÔNG làm lệch tiền mặt của ca");
    }

    [Fact]
    public async Task Chuyen_GiaoDichCuaDonKhacCungKhachSan_VaKhachSanKhac_HOTEL_MISMATCH_GocNguyenVen()
    {
        var (otherOrder, otherRoom) = _rig.SeedOtherBooking(1, "BK-2");
        var (foreignOrder, foreignRoom) = _rig.SeedOtherBooking(2, "BK-H2");
        var sameHotelOtherOrder = _rig.SeedTransaction(otherOrder, otherRoom, _rig.WaterService, 7_000m);
        var foreignService = _rig.SeedService(_rig.RevenueType, "H2", "Dịch vụ H2", price: 1_000m, hotelId: 2);
        var foreignTx = _rig.SeedTransaction(foreignOrder, foreignRoom, foreignService, 5_000m, hotelId: 2);
        var request = _rig.Request(FolioRig.Owner);
        var rowsBefore = _rig.Transactions();

        var crossOrder = await request.Service.MoveTransaction(_rig.Move("a", "page", 2, null, sameHotelOtherOrder));
        var crossHotel = await request.Service.MoveTransaction(_rig.Move("b", "page", 2, null, foreignTx));
        var foreignReservation = _rig.Move("c", "page", 2, null, foreignTx);
        foreignReservation.ReservationId = foreignOrder;
        var crossReservation = await request.Service.MoveTransaction(foreignReservation);

        await _rig.AssertRejectedAsync(request, crossOrder, "HOTEL_MISMATCH", rowsBefore);
        await _rig.AssertRejectedAsync(request, crossHotel, "HOTEL_MISMATCH", rowsBefore);
        await _rig.AssertRejectedAsync(request, crossReservation, "HOTEL_MISMATCH", rowsBefore);
        _rig.Base.Rows($"SELECT Page FROM \"Transaction\" WHERE Id IN ({sameHotelOtherOrder}, {foreignTx})").Should().Equal("1", "1");
    }

    [Fact]
    public async Task Chuyen_GuiLaiCungRequestId_ErrDup_Va_LechNgay_ErrDay_Va_ThieuNgay_ErrInput_Va_NguonLech_ErrState()
    {
        var request = _rig.Request(FolioRig.Owner);
        var id = await _rig.PostAsync(request, _rig.WaterService, 1m, "s1");

        var first = await request.Service.MoveTransaction(_rig.Move("same", "page", 2, null, id));
        var again = await request.Service.MoveTransaction(_rig.Move("same", "page", 3, null, id));
        var wrongDay = _rig.Move("d", "page", 3, null, id);
        wrongDay.ExpectedDate = FolioRig.Today.AddDays(1);
        var day = await request.Service.MoveTransaction(wrongDay);
        var noDate = _rig.Move("e", "page", 3, null, id);
        noDate.ExpectedDate = null;
        var input = await request.Service.MoveTransaction(noDate);
        var stale = _rig.Move("f", "page", 3, null, id);
        stale.ExpectedPage = 1;   // lúc mở hộp giao dịch ở trang 1, nay đã ở trang 2
        var state = await request.Service.MoveTransaction(stale);
        var stateAgain = await request.Service.MoveTransaction(stale);

        first.Status.Should().BeTrue(first.Message + request.Errors);
        again.Data.IsDuplicate.Should().BeTrue();
        again.Data.ResultCode.Should().Be("ERR-DUP");
        (await RowAsync(request, id)).Page.Should().Be(2, "lần gửi lại KHÔNG ghi lần hai (trang đích 3 bị bỏ qua)");
        day.Data.ResultCode.Should().Be("ERR-DAY");
        input.Data.ResultCode.Should().Be("ERR-INPUT");
        state.Data.ResultCode.Should().Be("ERR-STATE", state.Message);
        stateAgain.Data.ResultCode.Should().Be("ERR-STATE", "ERR-STATE lưu theo RequestId: gửi lại phát lại câu cũ");
        stateAgain.Message.Should().Be(state.Message);
        _rig.Requests().Should().Be(3, "lưu: dịch vụ, chuyển OK, ERR-STATE — ERR-DAY / ERR-INPUT không lưu");
    }

    [Fact]
    public async Task Chuyen_KhoaTheoThuTu_ThoiGian_DonDocQuyen_RoiGiaoDichTangDan_TrongGiaoDich()
    {
        var request = _rig.Request(FolioRig.Owner);
        var a = await _rig.PostAsync(request, _rig.WaterService, 1m, "s1");
        var b = await _rig.PostAsync(request, _rig.WaterService, 1m, "s2");
        request.Journal.Clear();

        (await request.Service.MoveTransaction(_rig.Move("m-1", "page", 2, null, b, a))).Status.Should().BeTrue();

        request.Journal.Should().HaveCount(3);
        request.Journal[0].Should().StartWith("time:").And.EndWith("tx=True");
        request.Journal[1].Should().Be($"reservation:{_rig.Reservation}:X:tx=True", "chuyển khoá ĐỘC QUYỀN luôn (decisions #30)");
        request.Journal[2].Should().Be($"transactions:{a},{b}:tx=True", "Id tăng dần dù lệnh gửi {b}, {a}");
    }

    [Fact]
    public async Task Chuyen_GhiChuQua500KyTu_BiChan_KhongGhi()
    {
        var request = _rig.Request(FolioRig.Owner);
        var id = await _rig.PostAsync(request, _rig.WaterService, 1m, "s1");
        var command = _rig.Move("m-1", "page", 2, null, id);
        command.Note = new string('x', 501);

        var response = await request.Service.MoveTransaction(command);

        response.Status.Should().BeFalse();
        response.Message.Should().Be("Ghi chú tối đa 500 ký tự");
        (await RowAsync(request, id)).Page.Should().Be(1);
    }
}
