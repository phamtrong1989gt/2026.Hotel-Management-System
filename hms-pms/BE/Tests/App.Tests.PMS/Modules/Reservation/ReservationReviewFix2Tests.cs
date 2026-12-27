using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Vòng sửa sau review độc lập #28 ĐỢT 2 (2026-12-01): (2) phòng đổi được đọc khoá phòng MỘT lần, kết quả không đổi; (3) đêm đã có tiền phòng = danh sách Folio CÔNG BỐ ở VW-06
/// (<see cref="FolioRoomFacts.ChargedNights"/>, decisions #35 chốt) — khớp định nghĩa «đã trả» của Folio (đêm miễn giá 0 / đã cắt KHÔNG có giao dịch thì không tính); (4) Q1: Cập nhật phòng-đơn
/// không đổi phòng khi không đổi ngày; (5) nhật ký Check-out / Huỷ mỗi trường một dòng; (6) chọn lại đối tác cũ KHÔNG là đổi; (8) VW-08 theo khoảng một lần (không N+1 theo đêm).
/// Đột biến chạy trên BẢN SAO ngoài cây git (lessons #3) — kết quả ghi ở báo cáo vòng sửa.
/// </summary>
public sealed class ReservationReviewFix2Tests : IDisposable
{
    private const string Today = "2026-11-21";
    private readonly ReservationRig _rig = new();

    public void Dispose() => _rig.Dispose();

    /// <summary>Đơn + phòng-đơn Checkin ở <paramref name="physical"/>, nhận <paramref name="fromDay"/> ngày trước hôm nay, trả sau <paramref name="days"/> ngày.</summary>
    private (int Reservation, int Room) CheckedIn(int physical, int fromDay = -1, int days = 3, string reference = "BK-2026-00001")
    {
        var start = ReservationRig.Today.AddDays(fromDay).AddHours(14);
        var (reservation, room) = _rig.SeedBooking(reference, roomId: physical, checkIn: start, days: days);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, ActualCheckInTime = '{ReservationRig.Text(start)}', StatusDateSystem = '{start:yyyy-MM-dd}' WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 3 WHERE Id = {reservation}");
        return (reservation, room);
    }

    private void Block(int roomId, DateTime start, DateTime? actualEnd = null, DateTime? plannedEnd = null)
        => _rig.Base.SeedRaw("RoomBlock", ("HotelId", 1), ("RoomId", roomId), ("Type", 1), ("Reason", "bảo trì"), ("StartDate", ReservationRig.Text(start)),
            ("PlannedEndDate", plannedEnd is { } p ? ReservationRig.Text(p) : null), ("ActualEndDate", actualEnd is { } a ? ReservationRig.Text(a) : null), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));

    // ─────────────── (2) GetMoveRooms: khoá phòng đọc MỘT lần, kết quả không đổi ───────────────

    [Fact]
    public async Task PhongDoiDuoc_BoPhongKhoaHieuLuc_GiuPhongKhoaDaHetHoacSauKhoang()
    {
        var (_, room) = CheckedIn(_rig.Room101, fromDay: -1, days: 3);
        var free = _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, _rig.Type, "103");
        var blockedNow = _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, _rig.Type, "104");
        var blockEnded = _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, _rig.Type, "105");
        var blockLater = _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, _rig.Type, "106");
        Block(blockedNow, ReservationRig.Today.AddDays(-2));
        Block(blockEnded, ReservationRig.Today.AddDays(-5), actualEnd: ReservationRig.Today.AddDays(-3));
        Block(blockLater, ReservationRig.Today.AddDays(10));

        var result = await _rig.Request().Service.GetMoveRooms(room);

        result.Status.Should().BeTrue(result.Message);
        result.Data.Rooms.Select(x => x.Code).Should().BeEquivalentTo(["102", "103", "105", "106"], "khoá hiệu lực trong khoảng còn lại chặn; khoá đã kết thúc / bắt đầu sau ngày trả không chặn");
        result.Data.Rooms.Select(x => x.RoomId).Should().Contain([free]).And.NotContain(blockedNow);
    }

    // ─────────────── (3) Đêm đã có tiền phòng = danh sách Folio công bố ───────────────

    [Fact]
    public async Task Vw06_ChargedNights_KhopDinhNghiaDaTraCuaFolio_DemMienVaDemCatKhongCoGiaoDichKhongTinh()
    {
        var (reservation, room) = CheckedIn(_rig.Room101, fromDay: -3, days: 4);   // đêm T-3, T-2, T-1, T
        var t = ReservationRig.Today;
        _rig.SeedPrice(room, t.AddDays(-3), 0, physicalRoom: _rig.Room101, status: 3);                    // miễn (giá 0), không giao dịch
        _rig.SeedPrice(room, t.AddDays(-2), 400_000, effective: false, physicalRoom: _rig.Room101, status: 3);   // đã cắt, không giao dịch
        _rig.SeedPrice(room, t.AddDays(-1), 400_000, physicalRoom: _rig.Room101, status: 3);
        _rig.SeedPrice(room, t, 400_000, physicalRoom: _rig.Room101, status: 3);
        _rig.SeedTransaction(reservation, room, room, 400_000, "ROOM_DAY", t.AddDays(-1));

        var facts = await _rig.Request().BalanceView.GetRoomFactsAsync(room);

        facts!.ChargedNights.Should().BeEquivalentTo([t.AddDays(-1)]);
        facts.MissingNights.Should().NotIntersectWith(facts.ChargedNights!, "đêm đã trả không thể còn thiếu");
        facts.MissingNights.Should().NotContain([t.AddDays(-3), t.AddDays(-2)], "đêm miễn / đã cắt không đòi tiền phòng");
    }

    [Fact]
    public async Task RaTrongNgayNhanPhong_DemGia0NhungDaCoRoomDay_BiChanNightHasCharge_TheoDanhSachFolio()
    {
        var (reservation, room) = CheckedIn(_rig.Room101, fromDay: 0, days: 2);
        _rig.SeedPrice(room, ReservationRig.Today, 0, physicalRoom: _rig.Room101, status: 3);   // giá 0 (suy luận cũ coi là «miễn» ⇒ không chặn)
        _rig.SeedPrice(room, ReservationRig.Today.AddDays(1), 0, physicalRoom: _rig.Room101, status: 3);
        _rig.SeedTransaction(reservation, room, room, 150_000, "ROOM_DAY", ReservationRig.Today);   // nhưng Folio ĐÃ ghi tiền phòng đêm hôm nay

        var result = await _rig.Request().Service.CheckOut(new CheckOutCommand
        {
            ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Checkin, ExpectedRoomId = _rig.Room101, ExpectedDate = Today, SameDayCheckout = true, EarlyDepartureReason = "khách đổi kế hoạch", RequestId = "co-sd",
        }, true);

        result.Data.ResultCode.Should().Be(ReservationEditRules.CodeNightHasCharge, result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 3").Should().Be(1);
    }

    // ─────────────── (4) Q1: không đổi ngày thì không đổi phòng ở Cập nhật phòng-đơn ───────────────

    [Fact]
    public async Task CapNhatPhongDon_DoiPhongKhongDoiNgay_NotSupported_KhongGhi()
    {
        var (_, room) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101);
        var result = await _rig.Request().Service.EditRoom(new EditReservationRoomCommand
        {
            ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, CheckInTime = ReservationRig.Today.AddHours(14), CheckOutTime = ReservationRig.Today.AddDays(2).AddHours(12),
            RoomId = _rig.Room102, Adults = 1, Childrens = 0, Babies = 0, IsBreakfast = false, RequestId = "er-q1",
        }, false);

        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be("NOT_SUPPORTED");
        result.Message.Should().Be(ReservationEditRules.MsgRoomChangeWithoutDates);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND RoomId = {_rig.Room101}").Should().Be(1);
    }

    // ─────────────── (5) Nhật ký mỗi trường một dòng ───────────────

    [Fact]
    public async Task CheckOut_NhatKyMoiTruongMotDong_GomCaDemBiCat()
    {
        var (_, room) = CheckedIn(_rig.Room101, fromDay: -1, days: 3);
        var t = ReservationRig.Today;
        for (var night = t.AddDays(-1); night < t.AddDays(2); night = night.AddDays(1))
            _rig.SeedPrice(room, night, 0, physicalRoom: _rig.Room101, status: 3);

        var r = _rig.Request();
        var result = await r.Service.CheckOut(new CheckOutCommand
        {
            ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Checkin, ExpectedRoomId = _rig.Room101, ExpectedDate = Today, EarlyDepartureReason = "về sớm", RequestId = "co-log",
        }, true);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        foreach (var field in new[] { "Trạng thái: In-house → Checked out", "Giờ rời thực tế:", "Ngày hệ thống của trạng thái:", "Ngày trạng thái trước:", "Giờ đổi trạng thái:", "Giờ trả:" })
            _rig.Base.Count($"SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'CheckOut:%' AND Action LIKE '%{field}%'").Should().BeGreaterThan(0, $"có dòng nhật ký {field}");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'CheckOut:%Hiệu lực: Có → Không%'").Should().Be(1, "đêm bị cắt (T+1) một dòng");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'CheckOut:%: Ngày hệ thống của trạng thái:%' AND Action LIKE '%Ngày trạng thái trước%'").Should().Be(0, "mỗi trường MỘT dòng riêng");
    }

    [Fact]
    public async Task Huy_NhatKyMoiTruongMotDong()
    {
        var (_, room) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101);
        var r = _rig.Request();
        var result = await r.Service.Cancel(new CancelReservationRoomCommand { ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, RequestId = "cx-log" }, false);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        foreach (var field in new[] { "phòng %Trạng thái: Booked → Cancelled", ": Ngày hệ thống của trạng thái:", "Ngày trạng thái trước:", "Giờ đổi trạng thái:" })
            _rig.Base.Count($"SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Cancel:%' AND Action LIKE '%{field}%'").Should().Be(1, $"có đúng một dòng {field}");
    }

    // ─────────────── (6) Chọn lại đối tác cũ KHÔNG là đổi ───────────────

    [Fact]
    public async Task DoiDoiTac_ChonLaiDoiTacCu_KhongGhiUpdatedDate_KhongPhatEv20_KhongNhatKy()
    {
        var (reservation, _) = _rig.SeedBooking("BK-2026-00001");
        var r = _rig.Request();
        var result = await r.Service.ChangePartner(new ChangeReservationPartnerCommand
        {
            ReservationId = reservation, PartnerId = _rig.Partner, Reason = "chọn lại", ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, RequestId = "cp-same",
        }, true);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Reservation\" WHERE Id = {reservation} AND UpdatedDate IS NULL").Should().Be(1);
        r.Events.Published.Should().NotContain(x => x.Event is ReservationChangedEvent);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'ChangePartner:%'").Should().Be(0);
    }

    // ─────────────── (8) VW-08 theo khoảng một lần ───────────────

    [Fact]
    public async Task CapNhatPhongDon_ThemBaDem_Vw08MotLanTheoKhoang_GiaDungTungDem()
    {
        var (_, room) = _rig.SeedBooking("BK-2026-00001", days: 1);
        _rig.SeedPrice(room, ReservationRig.Today, 500_000);
        var r = _rig.Request();
        r.DayPrices.Price = 610_000;
        var result = await r.Service.EditRoom(new EditReservationRoomCommand
        {
            ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, CheckInTime = ReservationRig.Today.AddHours(14), CheckOutTime = ReservationRig.Today.AddDays(4).AddHours(12),
            Adults = 1, Childrens = 0, Babies = 0, IsBreakfast = false, RequestId = "er-range",
        }, false);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        r.DayPrices.RangeCalls.Should().Be(1, "ba đêm mới tra MỘT lần theo khoảng");
        r.DayPrices.Calls.Should().Be(1, "không còn tra từng đêm");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND IsEffective = 1 AND CAST(Price AS REAL) = 610000").Should().Be(3);
    }

    [Fact]
    public async Task CapNhatPhongDon_ThieuGiaMotDemTrongKhoang_ThieuGia_KhongGhi()
    {
        var (_, room) = _rig.SeedBooking("BK-2026-00001", days: 1);
        _rig.SeedPrice(room, ReservationRig.Today, 500_000);
        var r = _rig.Request();
        r.DayPrices.Missing.Add(ReservationRig.Today.AddDays(2));
        var result = await r.Service.EditRoom(new EditReservationRoomCommand
        {
            ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, CheckInTime = ReservationRig.Today.AddHours(14), CheckOutTime = ReservationRig.Today.AddDays(4).AddHours(12),
            Adults = 1, Childrens = 0, Babies = 0, IsBreakfast = false, RequestId = "er-miss",
        }, false);

        result.Data.ResultCode.Should().Be(ReservationRules.CodeMissingPrice);
        result.Message.Should().Contain("đêm 23/11 —").And.NotContain("nhập giá thủ công", "câu dd/MM, không gợi ý giá tay ở EditRoom (decisions #97, điều phối chốt 2026-12-04)");
        _rig.Prices().Should().Be(1);
    }
}
