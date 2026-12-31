using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Đổi phòng K06 (F-06-06), Check-out K07 (F-06-07), Huỷ K08 / NoShow K09 + phí huỷ (F-06-08) — đợt 2 (A-113). Tiền / bill dùng VW-06, GATE-03 / GATE-04 và điểm nối phí huỷ THẬT của Folio trên cùng CSDL (lessons #29):
/// thiếu tiền phòng / bill còn số dư chặn, rời sớm / 0 đêm cần quyền + lý do, đêm đã có tiền phòng chặn, IDOR, RequestId (ERR-DUP), ERR-STATE / ERR-DAY. Reservation KHÔNG ghi bảng <c>Transaction</c> (chỉ Folio ghi phí huỷ).
/// Đột biến đã chạy 2026-12-01 (bản sao ngoài cây git — lessons #3), mỗi ca đều ĐỎ: bỏ chặn GATE-03 ⇒ <c>CheckOut_ThieuTienPhong</c>, <c>CheckOut_BillConSoDu</c>; bỏ chặn GATE-04 ⇒ <c>Huy_ConSoDuBill</c>;
/// bỏ kiểm quyền ShortenStay ⇒ <c>CheckOut_RoiSom</c>, <c>CheckOut_RaTrongNgayNhanPhong</c>; bỏ kiểm CancelHoldAny ⇒ <c>Huy_DonTamGiuNguoiKhacTao</c>; Folio bỏ chặn phí đơn tạm giữ ⇒ <c>PhiHuy_GhiQuaFolio</c>.
/// </summary>
public sealed class ReservationStayTests : IDisposable
{
    private const string Today = "2026-11-21";
    private readonly ReservationRig _rig = new();

    /// <summary>Đơn + phòng-đơn Checkin ở 101, nhận <paramref name="fromDay"/> ngày trước hôm nay, trả sau <paramref name="days"/> ngày; mọi đêm giá 0 (miễn tiền phòng) để GATE-03 đạt trừ khi test gieo khác.</summary>
    private (int Reservation, int Room) CheckedIn(int fromDay = -1, int days = 2, string reference = "BK-2026-00001", bool freeNights = true, int roomId = 0)
    {
        var start = ReservationRig.Today.AddDays(fromDay).AddHours(14);
        var physical = roomId == 0 ? _rig.Room101 : roomId;
        var (reservation, room) = _rig.SeedBooking(reference, roomId: physical, checkIn: start, days: days);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, ActualCheckInTime = '{ReservationRig.Text(start)}', StatusDateSystem = '{start:yyyy-MM-dd}' WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 3 WHERE Id = {reservation}");
        if (freeNights)
            for (var night = start.Date; night < start.Date.AddDays(days); night = night.AddDays(1))
                _rig.SeedPrice(room, night, 0, physicalRoom: physical, status: 3);
        return (reservation, room);
    }

    private CheckOutCommand CheckOut(int room, string requestId = "co-1", string date = Today, bool sameDay = false, string? reason = null, DateTime? actual = null, string? actualReason = null) => new()
    {
        ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Checkin, ExpectedRoomId = _rig.Room101, ExpectedDate = date, SameDayCheckout = sameDay, EarlyDepartureReason = reason,
        ActualCheckOutTime = actual, ActualCheckOutChangeReason = actualReason, RequestId = requestId,
    };

    // ─────────────── Check-out K07 ───────────────

    [Fact]
    public async Task CheckOut_DuDieuKien_GhiDuCot_GiaStatus4_DonCheckout_Ev08_GoiCongTrongGiaoDich_KhongGhiTransaction()
    {
        var (reservation, room) = CheckedIn(fromDay: -1, days: 2);
        _rig.Base.Execute($"UPDATE \"Room\" SET HousekeepingStatus = 2 WHERE Id = {_rig.Room101}");
        var r = _rig.Request();
        var result = await r.Service.CheckOut(CheckOut(room), false);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 4 AND ActualCheckOutTime IS NOT NULL AND StatusDateSystem = '{Today}' AND PrevStatusDateSystem = '2026-11-20' "
            + $"AND PrevHousekeepingStatus = 2 AND StatusChangedAt IS NOT NULL AND UpdatedUser = {ReservationRig.ActorId}").Should().Be(1);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND Status <> 4").Should().Be(0, "dòng giá đồng bộ Status 4");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Reservation\" WHERE Id = {reservation} AND Status = 4").Should().Be(1);
        r.Events.Published.Should().ContainSingle(x => x.Event is ReservationRoomCheckedOutEvent).Which.InTransaction.Should().BeTrue();
        r.Gate.CheckoutCalls.Should().ContainSingle().Which.CheckoutDate.Should().Be(ReservationRig.Today.AddDays(1));
        r.Gate.CalledInTransaction.Should().AllSatisfy(x => x.Should().BeTrue("GATE-03 chạy TRONG TX-04, dưới khoá"));
        r.Journal.Should().ContainInOrder($"rooms:{_rig.Room101}:Exclusive", $"reservation:{reservation}", $"reservationRoom:{room}", "gate:GATE-03");
        _rig.Transactions().Should().Be(0, "Check-out KHÔNG ghi giao dịch tiền");
    }

    [Fact]
    public async Task CheckOut_ThieuTienPhong_GiuNguyenThongDiepFolio_KhongDoiGi()
    {
        var (_, room) = CheckedIn(fromDay: -1, days: 2, freeNights: false);
        _rig.SeedPrice(room, ReservationRig.Today.AddDays(-1), 400_000, physicalRoom: _rig.Room101, status: 3);
        _rig.SeedPrice(room, ReservationRig.Today, 400_000, physicalRoom: _rig.Room101, status: 3);
        var result = await _rig.Request().Service.CheckOut(CheckOut(room), false);

        result.Data.ResultCode.Should().Be("THIEU_TIEN_PHONG");
        result.Message.Should().Contain("Chưa POS giao dịch vụ tiền phòng theo ngày/giờ", "MOD-06 hiện đúng thông điệp của bên trả vướng (R-06-07-11)");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 3").Should().Be(1);
        _rig.Requests().Should().Be(0, "vướng cổng KHÔNG lưu theo RequestId");
    }

    [Fact]
    public async Task CheckOut_BillConSoDu_SoDuBill_KhongDoiGi()
    {
        var (reservation, room) = CheckedIn();
        _rig.SeedTransaction(reservation, room, room, 120_000);
        var result = await _rig.Request().Service.CheckOut(CheckOut(room), false);

        result.Data.ResultCode.Should().Be("SO_DU_BILL");
        result.Message.Should().Contain("120.000");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 3").Should().Be(1);
    }

    [Fact]
    public async Task CheckOut_ThuKhongDinhPhong_LechThanhToanPhong_KhongDoiGi()
    {
        var (reservation, room) = CheckedIn();
        _rig.SeedTransaction(reservation, room, room, 120_000);
        _rig.SeedTransaction(reservation, room, null, -120_000, nature: 1, paymentKind: 0);   // Folio bằng 0 nhưng khoản thu không đính phòng (#148)
        var result = await _rig.Request().Service.CheckOut(CheckOut(room), false);

        result.Data.ResultCode.Should().Be("LECH_THANH_TOAN_PHONG");
        result.Message.Should().Contain("Phòng còn nợ 120.000");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 3").Should().Be(1);
    }

    [Fact]
    public async Task CheckOut_RoiSom_KhongQuyen_ShortenForbidden_CoQuyenThieuLyDo_DepartureChanged_DuThiCatNgayTra()
    {
        var (_, room) = CheckedIn(fromDay: -1, days: 4);   // trả 24/11 > ngày hệ thống + 1
        (await _rig.Request().Service.CheckOut(CheckOut(room, "co-1"), false)).Data.ResultCode.Should().Be("SHORTEN_FORBIDDEN");
        (await _rig.Request().Service.CheckOut(CheckOut(room, "co-2"), true)).Data.ResultCode.Should().Be("DEPARTURE_CHANGED");
        var r = _rig.Request();
        var ok = await r.Service.CheckOut(CheckOut(room, "co-3", reason: "khách về sớm"), true);

        ok.Status.Should().BeTrue(r.Errors + ok.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 4 AND CheckOutTime = '2026-11-22 12:00:00'").Should().Be(1, "ngày trả cắt về ngày hệ thống + 1, giữ phần giờ");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND IsEffective = 0").Should().Be(2, "đêm 22/11 và 23/11 bị cắt, KHÔNG xoá dòng");
        _rig.Prices().Should().Be(4);
    }

    [Fact]
    public async Task CheckOut_RaTrongNgayNhanPhong_CanQuyenVaLyDo_BoMoiDem_DemDaCoTienPhongThiChan()
    {
        var (reservation, room) = CheckedIn(fromDay: 0, days: 2);
        (await _rig.Request().Service.CheckOut(CheckOut(room, "s-1", sameDay: true), false)).Data.ResultCode.Should().Be("SHORTEN_FORBIDDEN");
        (await _rig.Request().Service.CheckOut(CheckOut(room, "s-2", sameDay: true), true)).Data.ResultCode.Should().Be("REASON_REQUIRED");

        _rig.Base.Execute($"UPDATE \"ReservationRoomPrice\" SET Price = 400000 WHERE ReservationRoomId = {room}");
        _rig.SeedTransaction(reservation, room, room, 400_000, "ROOM_DAY", ReservationRig.Today);
        _rig.SeedTransaction(reservation, room, room, -400_000, nature: 1, paymentKind: 0);
        var charged = await _rig.Request().Service.CheckOut(CheckOut(room, "s-3", sameDay: true, reason: "ra trong ngày"), true);
        charged.Data.ResultCode.Should().Be("NIGHT_HAS_CHARGE", "đêm bị bỏ đã có tiền phòng (R-06-07-23)");

        var (_, room2) = CheckedIn(fromDay: 0, days: 2, reference: "BK-2026-00002", roomId: _rig.Room102);
        var cmd = CheckOut(room2, "s-4", sameDay: true, reason: "ra trong ngày");
        cmd.ExpectedRoomId = _rig.Room102;
        var r = _rig.Request();
        var ok = await r.Service.CheckOut(cmd, true);
        ok.Status.Should().BeTrue(r.Errors + ok.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room2} AND CheckOutTime = '2026-11-21 12:00:00'").Should().Be(1, "ngày trả = ngày nhận (0 đêm)");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room2} AND IsEffective = 1").Should().Be(0);
        ok.Data.Warnings.Should().Contain(x => x.Contains("hệ thống không tự tính tiền phòng"));
    }

    /// <summary>R-08-09-36 (dev 2026-12-31, lỗi thấy trên màn thật): khách rời trước ngày trả thì không có phụ phí về muộn, nên hộp Check-out và câu báo ghi xong không được nhắc; trả đúng ngày mà muộn quá ân hạn thì vẫn nhắc.</summary>
    [Theory]
    [InlineData(-1, 1, false, null, true)]             // trả đúng hôm nay
    [InlineData(0, 1, false, null, false)]             // nhận hôm nay, trả ngày mai, tính đủ một đêm
    [InlineData(-1, 4, false, "khách về sớm", false)]  // rời sớm, cắt đêm
    [InlineData(0, 1, true, "ra trong ngày", false)]   // 0 đêm
    public async Task CheckOut_NhacPhuPhiVeMuon_ChiKhiDaToiNgayTra(int fromDay, int days, bool sameDay, string? reason, bool warned)
    {
        _rig.Base.Execute("UPDATE \"Hotel\" SET SettingCheckOutTime = '12:00', MinutesBlock = 10 WHERE Id = 1");
        _rig.SeedBoundService("EALOUT", "EAL_OUT");
        var (_, room) = CheckedIn(fromDay, days);
        var r = _rig.Request();

        var pre = await r.Service.GetCheckOutPrecheck(room);
        var result = await r.Service.CheckOut(CheckOut(room, sameDay: sameDay, reason: reason, actual: ReservationRig.Today.AddHours(16).AddMinutes(43)), true);

        pre.Status.Should().BeTrue(pre.Message);
        if (!warned)
            pre.Data.LateFeeWarning.Should().BeNull();
        result.Status.Should().BeTrue(r.Errors + result.Message);
        result.Data.Warnings.Where(x => x.Contains("về muộn")).Should().Equal(warned ? ["Giờ trả thực 16:43 muộn hơn giờ chuẩn 12:00 283 phút, chưa có phụ phí về muộn"] : []);
        r.Gate.CheckoutCalls.Should().HaveCount(2).And.OnlyContain(x => x.SystemDate == ReservationRig.Today, "hộp và lệnh cùng truyền ngày hệ thống cho cổng");
    }

    [Fact]
    public async Task CheckOut_NgayTraDaQua_ReturnDatePast_SuaGioRoiKhongQuyen_NotAllowed()
    {
        var (_, room) = CheckedIn(fromDay: -3, days: 2);   // trả 20/11 < 21/11
        (await _rig.Request().Service.CheckOut(CheckOut(room), false)).Data.ResultCode.Should().Be("RETURN_DATE_PAST");

        var (_, room2) = CheckedIn(fromDay: -1, days: 2, reference: "BK-2026-00002", roomId: _rig.Room102);
        var cmd = CheckOut(room2, "co-x", actual: ReservationRig.Today.AddHours(9), actualReason: "khách đi lúc 9h");
        cmd.ExpectedRoomId = _rig.Room102;
        // dev chốt 2026-12-04 (decisions #101, R-06-07-7 ĐỔI): giờ trả thực tế sửa TUỲ Ý trong giới hạn — KHÔNG còn cần mã EditActualCheckOut / lý do.
        var ok = await _rig.Request().Service.CheckOut(cmd, true);
        ok.Status.Should().BeTrue(ok.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room2} AND Status = 4 AND ActualCheckOutTime = '{ReservationRig.Text(ReservationRig.Today.AddHours(9))}'").Should().Be(1, "ghi đúng giờ trả thực tế người dùng xác nhận");
    }

    [Fact]
    public async Task CheckOut_ErrState_ErrDay_Idor_GuiLaiCungRequestId_TraKetQuaCu()
    {
        var (_, room) = CheckedIn();
        (await _rig.Request().Service.CheckOut(CheckOut(room, "co-d", date: "2026-11-20"), false)).Data.ResultCode.Should().Be("ERR-DAY");
        var stale = CheckOut(room, "co-s");
        stale.ExpectedRoomId = _rig.Room102;
        (await _rig.Request().Service.CheckOut(stale, false)).Data.ResultCode.Should().Be("ERR-STATE");

        var first = await _rig.Request().Service.CheckOut(CheckOut(room, "co-ok"), false);
        first.Status.Should().BeTrue(first.Message);
        var again = await _rig.Request().Service.CheckOut(CheckOut(room, "co-ok"), false);
        again.Data.IsDuplicate.Should().BeTrue("gửi lại sau commit trả kết quả cũ (ERR-DUP)");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'CheckOut: phòng %Trạng thái: In-house → Checked out%'").Should().Be(1, "không ghi lần hai (nhật ký mỗi trường một dòng — đếm dòng Status)");

        var (_, other) = _rig.SeedBooking("BK-2026-00099", hotelId: 2, partnerId: _rig.OtherPartner, typeId: _rig.Type2);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, RoomId = {_rig.OtherRoom} WHERE Id = {other}");
        var idor = CheckOut(other, "co-i");
        idor.ExpectedRoomId = _rig.OtherRoom;
        (await _rig.Request().Service.CheckOut(idor, true)).Status.Should().BeFalse("phòng của đơn khách sạn khác (IDOR)");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {other} AND Status = 3").Should().Be(1);
    }

    // ─────────────── Đổi phòng K06 ───────────────

    private ChangeRoomCommand Move(int room, int to, string? reason = "điều hoà hỏng", int? priceMode = null, int? expectedRoom = null, string requestId = "mv-1") => new()
    {
        ReservationRoomId = room, RoomId = to, ExpectedStatus = EReservationRoomStatus.Checkin, ExpectedRoomId = expectedRoom ?? _rig.Room101, PriceMode = priceMode, Reason = reason, RequestId = requestId,
    };

    [Fact]
    public async Task DoiPhong_GhiLichSu_GiuDemDaQua_DoiDemTuNgayHeThong_KhongDoiStatusDateSystem_Ev04()
    {
        var (reservation, room) = CheckedIn(fromDay: -1, days: 3);
        var r = _rig.Request();
        var result = await r.Service.ChangeRoom(Move(room, _rig.Room102));

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"RoomMoveHistory\" WHERE ReservationRoomId = {room} AND FromRoomId = {_rig.Room101} AND ToRoomId = {_rig.Room102} AND FromRoomTypeId = {_rig.Type} AND ToRoomTypeId = {_rig.Type} "
            + $"AND MovedDateSystem = '{Today}' AND Reason = 'điều hoà hỏng'").Should().Be(1);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND RoomId = {_rig.Room102} AND StatusDateSystem = '2026-11-20' AND Status = 3").Should().Be(1, "KHÔNG ghi đè StatusDateSystem (R-06-06-15)");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND Date < '{Today}' AND RoomId = {_rig.Room101}").Should().Be(1, "đêm trước ngày hệ thống GIỮ phòng cũ");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND Date >= '{Today}' AND RoomId = {_rig.Room102}").Should().Be(2);
        r.Events.Published.Should().ContainSingle(x => x.Event is ReservationRoomMovedEvent).Which.InTransaction.Should().BeTrue();
        r.Journal.Should().ContainInOrder("date:65:tx=True", "availability:65:tx=True", $"rooms:{_rig.Room101},{_rig.Room102}:Exclusive", $"reservation:{reservation}", $"reservationRoom:{room}");   // A-146: Reservation TRƯỚC ReservationRoom
        (await _rig.Request().Service.GetRoomMoves(room)).Data.Should().ContainSingle().Which.ToRoomCode.Should().Be("102");
    }

    [Fact]
    public async Task DoiPhong_PhongDichDangCoKhach_ErrRoom_CungPhong_ThieuLyDo_PhongLech_ErrState()
    {
        var (_, room) = CheckedIn();
        CheckedIn(reference: "BK-2026-00002", roomId: _rig.Room102);

        (await _rig.Request().Service.ChangeRoom(Move(room, _rig.Room102, requestId: "m1"))).Data.ResultCode.Should().Be("ERR-ROOM", "đổi chéo / phòng có khách (R-06-06-26)");
        (await _rig.Request().Service.ChangeRoom(Move(room, _rig.Room101, requestId: "m2"))).Message.Should().Be(ReservationEditRules.MsgSameRoom);
        (await _rig.Request().Service.ChangeRoom(Move(room, _rig.Room102, reason: "  ", requestId: "m3"))).Data.ResultCode.Should().Be("REASON_REQUIRED");
        (await _rig.Request().Service.ChangeRoom(Move(room, _rig.Room102, expectedRoom: _rig.Room102, requestId: "m4"))).Data.ResultCode.Should().Be("ERR-STATE");
        _rig.Moves().Should().Be(0);
    }

    [Fact]
    public async Task DoiPhong_KhacLoai_TinhLaiGia_ChiDemChuaCoTienPhong_PhongKhachSanKhac_Chan()
    {
        var otherType = _rig.Base.SeedRoomType(1, "LP9", "Loại 9");
        var suite = _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, otherType, "901");
        var (reservation, room) = CheckedIn(fromDay: 0, days: 2, freeNights: false);
        _rig.SeedPrice(room, ReservationRig.Today, 400_000, physicalRoom: _rig.Room101, status: 3);
        _rig.SeedPrice(room, ReservationRig.Today.AddDays(1), 400_000, physicalRoom: _rig.Room101, status: 3);
        _rig.SeedTransaction(reservation, room, room, 400_000, "ROOM_DAY", ReservationRig.Today);

        (await _rig.Request().Service.ChangeRoom(Move(room, _rig.OtherRoom, requestId: "x0"))).Status.Should().BeFalse("phòng của khách sạn khác");
        var r = _rig.Request();
        r.DayPrices.Price = 900_000;
        var result = await r.Service.ChangeRoom(Move(room, suite, priceMode: 1, requestId: "x1"));

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND CAST(Price AS REAL) = 900000").Should().Be(1, "đêm hôm nay đã có tiền phòng giữ giá cũ");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND RoomTypeId = {otherType}").Should().Be(1);
    }

    // ─────────────── Huỷ K08 / NoShow K09 / phí huỷ ───────────────

    private CancelReservationRoomCommand Close(int room, string requestId = "cx-1", string date = Today, string? reason = null)
        => new() { ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = date, Reason = reason, RequestId = requestId };

    [Fact]
    public async Task Huy_PhongDonDuyNhat_DonCancel_GiaStatus2_Ev09_GoiGate04TrongGiaoDich()
    {
        var (reservation, room) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101);
        _rig.SeedPrice(room, ReservationRig.Today, 400_000);
        var r = _rig.Request();
        var result = await r.Service.Cancel(Close(room, reason: "khách huỷ"), false);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 2 AND StatusDateSystem = '{Today}' AND StatusChangedAt IS NOT NULL").Should().Be(1);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND Status = 2").Should().Be(1);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Reservation\" WHERE Id = {reservation} AND Status = 2").Should().Be(1);
        r.Events.Published.Should().ContainSingle(x => x.Event is ReservationRoomCancelledEvent).Which.Event.As<ReservationRoomCancelledEvent>().Kind.Should().Be(EReservationRoomStatus.Cancel);
        r.Gate.CancelCalls.Should().ContainSingle();
        r.Gate.CalledInTransaction.Should().AllSatisfy(x => x.Should().BeTrue());
        _rig.ReservationRooms().Should().Be(1, "KHÔNG xoá bản ghi");
    }

    [Fact]
    public async Task Huy_ConSoDuBill_SoDuBill_KhongDoi_PhongKhacDangO_DonVanCheckin()
    {
        var (reservation, room) = _rig.SeedBooking("BK-2026-00001");
        _rig.SeedTransaction(reservation, room, room, -3_000_000, nature: 1, paymentKind: 1);   // cọc
        (await _rig.Request().Service.Cancel(Close(room), false)).Data.ResultCode.Should().Be("SO_DU_BILL");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 1").Should().Be(1);

        var (reservation2, room2) = _rig.SeedBooking("BK-2026-00002");
        _rig.SeedRoom(reservation2, status: 3, roomId: _rig.Room102);
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 3 WHERE Id = {reservation2}");
        (await _rig.Request().Service.Cancel(Close(room2, "cx-2"), false)).Status.Should().BeTrue();
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Reservation\" WHERE Id = {reservation2} AND Status = 3").Should().Be(1, "huỷ một phòng khi phòng khác đã Check-in ⇒ đơn vẫn Checkin (R-06-08-20)");
    }

    [Fact]
    public async Task NoShow_ChuaToiNgayNhan_ChuaDenNgay_ToiNgay_DonNoShow()
    {
        var (_, future) = _rig.SeedBooking("BK-2026-00001", checkIn: ReservationRig.Today.AddDays(2).AddHours(14));
        (await _rig.Request().Service.NoShow(Close(future))).Data.ResultCode.Should().Be("CHUA_DEN_NGAY");

        var (reservation, room) = _rig.SeedBooking("BK-2026-00002");
        var ok = await _rig.Request().Service.NoShow(Close(room, "ns-2"));
        ok.Status.Should().BeTrue(ok.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Reservation\" WHERE Id = {reservation} AND Status = 0").Should().Be(1);
    }

    [Fact]
    public async Task Huy_DonTamGiuNguoiKhacTao_KhongQuyen_ChiNguoiTaoHuy_CoQuyenThieuLyDo_Chan_LyDoBatBuocKhiDaHoanTacCheckIn()
    {
        var (_, held) = _rig.SeedBooking("BK-2026-00001", hold: true);   // CreatedUser = 0 ≠ người đang đăng nhập
        (await _rig.Request().Service.Cancel(Close(held, "h-1"), false)).Data.ResultCode.Should().Be("CHI_NGUOI_TAO_HUY");
        (await _rig.Request().Service.Cancel(Close(held, "h-2"), true)).Data.ResultCode.Should().Be("REASON_REQUIRED");
        (await _rig.Request().Service.Cancel(Close(held, "h-3", reason: "quá hạn giữ"), true)).Status.Should().BeTrue();

        var (reservation, _) = _rig.SeedBooking("BK-2026-00002");
        var undone = _rig.SeedRoom(reservation, undo: 1);
        (await _rig.Request().Service.Cancel(Close(undone, "u-1"), false)).Data.ResultCode.Should().Be("REASON_REQUIRED", "phòng của đơn đã từng hoàn tác Check-in (R-06-08-22)");
    }

    [Fact]
    public async Task PhiHuy_GhiQuaFolio_Cancel_Fee_RoiHuyKhiBillVe0_DonTamGiuKhongCoPhi_ChuaGanDichVu()
    {
        var (reservation, room) = _rig.SeedBooking("BK-2026-00001");
        ChargeCancelFeeCommand Fee(int target, decimal amount, string id) => new() { ReservationRoomId = target, FeeAmount = amount, FolioReservationRoomId = target, Page = 1, ExpectedDate = ReservationRig.Today, RequestId = id };

        (await _rig.Request().Service.ChargeCancelFee(Fee(room, 100_000, "f-0"))).Data.ResultCode.Should().Be("FEE_BINDING_MISSING");
        _rig.SeedBoundService("PHIHUY", "CANCEL_FEE");
        (await _rig.Request().Service.ChargeCancelFee(Fee(room, 0, "f-1"))).Data.ResultCode.Should().Be("FEE_AMOUNT_INVALID");

        var r = _rig.Request();
        var fee = await r.Service.ChargeCancelFee(Fee(room, 1_155_000, "f-2"));
        fee.Status.Should().BeTrue(fee.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Transaction\" WHERE ReservationId = {reservation} AND BindingCode = 'CANCEL_FEE' AND CAST(Total AS REAL) = 1155000 AND UseReservationRoomId = {room}").Should().Be(1);
        (await _rig.Request().Service.ChargeCancelFee(Fee(room, 1_155_000, "f-2"))).Data.IsDuplicate.Should().BeTrue("cùng RequestId không ghi phí lần hai");
        _rig.Transactions().Should().Be(1);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 1").Should().Be(1, "ghi phí KHÔNG huỷ phòng (TX-05 riêng)");

        (await _rig.Request().Service.Cancel(Close(room, "cx-f"), false)).Data.ResultCode.Should().Be("SO_DU_BILL", "phí chưa thanh toán ⇒ bill dương");
        _rig.SeedTransaction(reservation, room, room, -1_155_000, nature: 1, paymentKind: 0);
        (await _rig.Request().Service.Cancel(Close(room, "cx-g"), false)).Status.Should().BeTrue();

        var (_, held) = _rig.SeedBooking("BK-2026-00002", hold: true);
        (await _rig.Request().Service.ChargeCancelFee(Fee(held, 100_000, "f-h"))).Data.ResultCode.Should().Be("HOLD_NO_FEE");
    }

    [Fact]
    public async Task PrecheckHuy_BillDichMacDinhLaBillCoc_PhiGoiY_KhongGhiGi()
    {
        var (reservation, room) = _rig.SeedBooking("BK-2026-00001");
        _rig.SeedTransaction(reservation, room, room, -3_000_000, nature: 1, paymentKind: 1, page: 2);
        var before = _rig.Transactions();
        var result = await _rig.Request().Service.GetCancelPrecheck(room);

        result.Status.Should().BeTrue(result.Message);
        result.Data.DefaultPage.Should().Be(2);
        result.Data.SuggestedFee.Should().Be(3_000_000);
        result.Data.Bills.Should().ContainSingle().Which.Balance.Should().Be(-3_000_000);
        result.Data.Blocks.Should().NotBeEmpty();
        _rig.Transactions().Should().Be(before);
    }

    public void Dispose() => _rig.Dispose();
}
