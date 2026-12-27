using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>Khách trong phòng F-06-09 (TX-10) và đọc F-06-01 (phạm vi khách sạn, bộ lọc, trang). Đột biến đã chạy: bỏ kiểm khách cuối ⇒ <c>KhachCuoiCuaPhongCheckin</c> đỏ; bỏ HotelId trong VW-09 ⇒ <c>KhachKhacKhachSan</c> đỏ.</summary>
public sealed class ReservationGuestAndReadTests : IDisposable
{
    private readonly ReservationRig _rig = new();

    private (int Reservation, int Room, ReservationRequest Request) Booking(string reference = "BK-2026-00001", EReservationRoomStatus status = EReservationRoomStatus.Booked)
    {
        var (reservation, room) = _rig.SeedBooking(reference, roomId: _rig.Room101);
        if (status != EReservationRoomStatus.Booked)
            _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = {(int)status}, ActualCheckInTime = '2026-11-21 14:05:00' WHERE Id = {room}");
        var r = _rig.Request();
        r.Customers.Add(1, 500, "Trần Thị B");
        r.Customers.Add(2, 600, "Khách khách sạn 2");
        return (reservation, room, r);
    }

    private AddGuestCommand Add(int room, int customer, EReservationRoomStatus expected = EReservationRoomStatus.Booked, string id = "g-1")
        => new() { ReservationRoomId = room, CustomerId = customer, ExpectedStatus = expected, RequestId = id };

    [Fact]
    public async Task GanKhach_GhiMotDong_PhatEv19Vao_KhoaDocQuyenRoiChiaSe_KhongKhoaTimeSystem()
    {
        var (_, room, r) = Booking();
        var result = await r.Service.AddGuest(Add(room, 500));

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomCustomer\" WHERE ReservationRoomId = {room} AND CustomerId = 500 AND CheckOutTime IS NULL AND NoIdDocument = 0").Should().Be(1);
        r.Journal.Should().Equal($"reservationRoom:{room}", "customer:500");
        r.Events.Published.Where(x => x.Event is ReservationGuestChangedEvent g && g.Kind == "VAO").Should().ContainSingle().Which.InTransaction.Should().BeTrue();
    }

    [Fact]
    public async Task KhachKhacKhachSan_KhachDaOTrongPhong_VaPhongDonDaDong_BiTuChoi()
    {
        var (_, room, r) = Booking();
        (await r.Service.AddGuest(Add(room, 600, id: "g-1"))).Data.ResultCode.Should().Be("HOTEL_MISMATCH");
        (await r.Service.AddGuest(Add(room, 500, id: "g-2"))).Status.Should().BeTrue();
        (await r.Service.AddGuest(Add(room, 500, id: "g-3"))).Data.ResultCode.Should().Be("ALREADY_IN_ROOM");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomCustomer\" WHERE ReservationRoomId = {room}").Should().Be(1);

        var (_, closed, r2) = Booking("BK-2026-00002", EReservationRoomStatus.Checkout);
        (await r2.Service.AddGuest(Add(closed, 500, EReservationRoomStatus.Checkout, "g-4"))).Data.ResultCode.Should().Be("ERR-STATE");
    }

    [Fact]
    public async Task KhachDaAnDanh_BiTuChoi()
    {
        var (_, room, r) = Booking();
        r.Customers.Add(1, 700, "Đã ẩn", anonymized: true);
        var result = await r.Service.AddGuest(Add(room, 700));

        result.Data.ResultCode.Should().Be("CUSTOMER_ANONYMIZED");
        result.Message.Should().Be(ReservationRules.MsgCustomerAnonymized);
    }

    [Fact]
    public async Task KhachCuoiCuaPhongCheckin_KhongGoDuoc_PhongBookingGoHetDuoc()
    {
        var (_, room, r) = Booking(status: EReservationRoomStatus.Checkin);
        var line = _rig.SeedGuest(room, 500);
        var blocked = await r.Service.RemoveGuest(new RemoveGuestCommand { ReservationRoomCustomerId = line, ExpectedStatus = EReservationRoomStatus.Checkin, RequestId = "rm-1" });
        blocked.Data.ResultCode.Should().Be("LAST_GUEST");
        blocked.Message.Should().Contain("khách cuối cùng").And.Contain("101");

        var second = _rig.SeedGuest(room, 501);
        r.Customers.Add(1, 501, "Khách hai");
        var ok = await r.Service.RemoveGuest(new RemoveGuestCommand { ReservationRoomCustomerId = line, ExpectedStatus = EReservationRoomStatus.Checkin, RequestId = "rm-2" });
        ok.Status.Should().BeTrue(r.Errors + ok.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomCustomer\" WHERE Id = {line} AND CheckOutTime IS NOT NULL").Should().Be(1, "gỡ khách chỉ ghi giờ rời, KHÔNG xoá dòng");
        _rig.Base.Count("SELECT COUNT(*) FROM \"ReservationRoomCustomer\"").Should().Be(2);
        (await r.Service.RemoveGuest(new RemoveGuestCommand { ReservationRoomCustomerId = line, ExpectedStatus = EReservationRoomStatus.Checkin, RequestId = "rm-3" })).Data.ResultCode.Should().Be("ALREADY_REMOVED");
        second.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task TickKhongCoGiayTo_ChanKhiKhachDaDuGiayTo_VaChoBatKhiThieu()
    {
        var (_, room, r) = Booking();
        var enough = _rig.SeedGuest(room, 500);
        (await r.Service.ToggleNoIdDocument(new ToggleNoIdDocumentCommand { ReservationRoomCustomerId = enough, NoIdDocument = true, ExpectedStatus = EReservationRoomStatus.Booked, RequestId = "t-1" }))
            .Data.ResultCode.Should().Be("NO_ID_NOT_ALLOWED");

        r.Customers.Add(1, 501, "Trẻ em", card: null, type: null);
        var missing = _rig.SeedGuest(room, 501);
        var ok = await r.Service.ToggleNoIdDocument(new ToggleNoIdDocumentCommand { ReservationRoomCustomerId = missing, NoIdDocument = true, ExpectedStatus = EReservationRoomStatus.Booked, RequestId = "t-2" });
        ok.Status.Should().BeTrue(r.Errors + ok.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomCustomer\" WHERE Id = {missing} AND NoIdDocument = 1").Should().Be(1);
        r.Events.Published.Should().BeEmpty("phòng của đơn Booked đổi cờ KHÔNG phát EV-19 (R-06-09-24)");
    }

    [Fact]
    public async Task ThemKhachMoi_CreatedThiGan_DuplicateThiChiTraUngVien()
    {
        var (_, room, r) = Booking();
        var command = new AddNewGuestCommand { ReservationRoomId = room, FullName = "Khách mới", Sex = ESex.Male, NationalityId = 1, ExpectedStatus = EReservationRoomStatus.Booked, RequestId = "n-1", Email = "a@b.vn", GrantEmailConsent = true };
        r.Customers.Add(1, 900, "Khách mới");
        var created = await r.Service.AddNewGuest(command);
        created.Status.Should().BeTrue(r.Errors + created.Message);
        created.Data.Outcome.Should().Be("Created");
        r.CustomerCommands.Created.Single().HotelId.Should().Be(1, "CMD-04 kèm HotelId của đơn");
        r.CustomerCommands.Consents.Single().Channel.Should().Be(ENotificationChannel.Email);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomCustomer\" WHERE ReservationRoomId = {room} AND CustomerId = 900").Should().Be(1);

        r.CustomerCommands.NextOutcome = ECustomerCommandOutcome.Duplicate;
        command.RequestId = "n-2";
        var duplicate = await r.Service.AddNewGuest(command);
        duplicate.Data.Outcome.Should().Be("Duplicate");
        duplicate.Data.CandidateIds.Should().Equal(901, 902);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomCustomer\" WHERE ReservationRoomId = {room}").Should().Be(1, "Duplicate KHÔNG gán");
    }

    [Fact]
    public async Task DanhSachDon_ChiThayDonKhachSanDangMo_GetByIdKhachSanKhacKhongTonTai()
    {
        var (mine, _) = _rig.SeedBooking("BK-2026-00001");
        var (theirs, _) = _rig.SeedBooking("BK-2026-00002", hotelId: 2, partnerId: _rig.OtherPartner, typeId: _rig.Type2);
        var r = _rig.Request();
        var list = await r.Service.SearchPagedAsync(new ReservationSearchPagedCommand());

        list.Status.Should().BeTrue(r.Errors + list.Message);
        list.Data.Select(x => x.Id).Should().Equal(mine);
        (await r.Service.GetById(theirs)).Status.Should().BeFalse();
        (await r.Service.GetById(mine)).Data.ReadOnly.Should().BeFalse();
    }

    [Fact]
    public async Task GetById_TraKhoangLuuTru_NhanSomNhat_TraMuonNhat_ChoDaiDauHopChiTiet()
    {
        // Dev 2026-12-03 (ảnh hộp chi tiết): ô «Lưu trú» của dải đầu hiện «—» vì GetById không điền Arrival / Departure (chỉ Search điền).
        var (reservation, _) = _rig.SeedBooking("BK-2026-00009", checkIn: ReservationRig.Today.AddHours(14), days: 2);
        _rig.Base.SeedRaw("ReservationRoom", ("ReservationId", reservation), ("HotelId", 1), ("RoomTypeId", _rig.Type), ("Status", 1), ("RentalType", 0),
            ("CheckInTime", ReservationRig.Text(ReservationRig.Today.AddDays(1).AddHours(14))), ("CheckOutTime", ReservationRig.Text(ReservationRig.Today.AddDays(4).AddHours(12))),
            ("Adults", 1), ("IsDefaultPrice", 1), ("Price", "0.0"), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var r = _rig.Request();

        var detail = await r.Service.GetById(reservation);

        detail.Status.Should().BeTrue(r.Errors + detail.Message);
        detail.Data.Arrival.Should().Be(ReservationRig.Today.AddHours(14), "nhận sớm nhất trong các phòng của đơn");
        detail.Data.Departure.Should().Be(ReservationRig.Today.AddDays(4).AddHours(12), "trả muộn nhất trong các phòng của đơn");
    }

    [Fact]
    public async Task DanhSachDon_CoTrangSai_TuKhoaVaKhoangNgay_BiTuChoiKhongTraDong()
    {
        _rig.SeedBooking("BK-2026-00001");
        var r = _rig.Request();
        (await r.Service.SearchPagedAsync(new ReservationSearchPagedCommand { PageSize = 30 })).Message.Should().Be(ReservationRules.MsgPageSize);
        (await r.Service.SearchPagedAsync(new ReservationSearchPagedCommand { ArrivalFrom = new DateOnly(2026, 11, 1) })).Message.Should().Be(ReservationRules.MsgRangeIncomplete);
        var oneChar = await r.Service.SearchPagedAsync(new ReservationSearchPagedCommand { Keyword = "x" });
        oneChar.Data.Should().HaveCount(1, "đúng 1 ký tự thì chưa tìm, danh sách giữ nguyên");
    }

    [Fact]
    public async Task TimTheoMaDatPhongVaSoPhong_TrongCungTruyVan()
    {
        _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101);
        _rig.SeedBooking("BK-2026-00002", roomId: _rig.Room102);
        var r = _rig.Request();

        var byReference = await r.Service.SearchPagedAsync(new ReservationSearchPagedCommand { Keyword = "00002" });
        byReference.Status.Should().BeTrue(r.Errors);
        byReference.Data.Select(x => x.BookingReference).Should().Equal("BK-2026-00002");
        (await r.Service.SearchPagedAsync(new ReservationSearchPagedCommand { Keyword = "101" })).Data.Select(x => x.BookingReference).Should().Equal("BK-2026-00001");
    }

    [Fact]
    public async Task DanTamGiuQuaHan_DemMotTruyVan_DonKhongTamGiuKhongVao()
    {
        var (held, _) = _rig.SeedBooking("BK-2026-00001", hold: true);
        _rig.Base.Execute($"UPDATE \"Reservation\" SET HoldUntil = '2000-01-01 00:00:00' WHERE Id = {held}");
        var (free, _) = _rig.SeedBooking("BK-2026-00002");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET HoldUntil = '2000-01-01 00:00:00' WHERE Id = {free}");
        var r = _rig.Request();

        (await r.Service.GetOverdueHoldCount()).Data.Count.Should().Be(1, "đơn IsHold false không bao giờ vào dải dù còn HoldUntil cũ");
        (await r.Service.SearchPagedAsync(new ReservationSearchPagedCommand { OnlyOverdueHold = true })).Data.Select(x => x.Id).Should().Equal(held);
    }

    public void Dispose() => _rig.Dispose();
}
