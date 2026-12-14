using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Loại phòng «Không lưu trú» (hội trường — A-186) ở Đặt phòng: Check-in không bắt khách / giấy tờ (R-06-05-32), không nhắc, gỡ hết khách được,
/// và không đổi phòng / đổi loại phòng qua lại với loại lưu trú (R-06-06-33, R-06-04-34). Phòng-đơn loại thường giữ nguyên luật cũ.
/// </summary>
public sealed class ReservationNonLodgingTests : IDisposable
{
    private const string Today = "2026-11-21";
    private readonly ReservationRig _rig = new();
    private readonly int _hallType;
    private readonly int _hall1;
    private readonly int _hall2;

    public ReservationNonLodgingTests()
    {
        _hallType = _rig.Base.SeedRaw("RoomType", ("HotelId", 1), ("Code", "HT"), ("Name", "Hội trường"), ("GuestNumber", 20), ("Order", 9), ("Status", 1), ("IsNonLodging", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        _hall1 = _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, _hallType, "HT1");
        _hall2 = _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, _hallType, "HT2");
    }

    public void Dispose() => _rig.Dispose();

    private CheckInCommand CheckIn(int room, int roomId, string requestId = "ci-1")
        => new() { ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedRoomId = roomId, ExpectedDate = Today, AcknowledgedWarnings = true, RequestId = requestId };   // cảnh báo buồng phòng / ngày hệ thống trễ không thuộc luật này

    private static ChangeReservationRoomTypeCommand ChangeType(int room, int roomType, string requestId) => new()
    {
        ReservationRoomId = room, RoomTypeId = roomType, PriceMode = 0, Reason = "khách đổi ý", ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, RequestId = requestId,
    };

    private static ChangeRoomCommand Move(int room, int from, int to, string requestId = "mv-1") => new()
    {
        ReservationRoomId = room, RoomId = to, ExpectedStatus = EReservationRoomStatus.Checkin, ExpectedRoomId = from, Reason = "đổi sảnh", RequestId = requestId,
    };

    [Fact]
    public async Task CheckIn_PhongKhongLuuTru_KhongCanKhach_KhongCanhBaoDuKhach()
    {
        var (_, room) = _rig.SeedBooking("BK-2026-00001", roomId: _hall1, typeId: _hallType);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Adults = 20 WHERE Id = {room}");

        var precheck = await _rig.Request().Service.GetCheckInPrecheck(room);
        precheck.Data!.CanCheckIn.Should().BeTrue(precheck.Data.BlockMessage);
        precheck.Data.Warnings.Should().NotContain(x => x.Contains("khách đã gán"), "không nhắc đủ khách");

        var r = _rig.Request();
        var result = await r.Service.CheckIn(CheckIn(room, _hall1));
        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 3").Should().Be(1);
    }

    [Fact]
    public async Task CheckIn_PhongKhongLuuTru_CoKhachThieuGiayTo_VanDuoc()
    {
        var (_, room) = _rig.SeedBooking("BK-2026-00002", roomId: _hall1, typeId: _hallType);
        var r = _rig.Request();
        r.Customers.Add(1, 501, "Người liên hệ", card: null, type: null);
        _rig.SeedGuest(room, 501);

        var guests = await r.Service.GetRoomGuests(room);
        guests.Data!.Hint.Should().BeNull("loại Không lưu trú không nhắc thiếu khách / thiếu giấy tờ");

        var result = await r.Service.CheckIn(CheckIn(room, _hall1));
        result.Status.Should().BeTrue(r.Errors + result.Message);
    }

    [Fact]
    public async Task GoKhachCuoi_PhongKhongLuuTruDangO_Duoc_VaDongPhongNeuCo()
    {
        var (reservation, room) = _rig.SeedBooking("BK-2026-00003", roomId: _hall1, typeId: _hallType);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3 WHERE Id = {room}");
        var line = _rig.SeedGuest(room, 500);
        var r = _rig.Request();
        r.Customers.Add(1, 500, "Người liên hệ");

        var removed = await r.Service.RemoveGuest(new RemoveGuestCommand { ReservationRoomCustomerId = line, ExpectedStatus = EReservationRoomStatus.Checkin, RequestId = "rm-1" });

        removed.Status.Should().BeTrue(r.Errors + removed.Message);
        var rows = (await _rig.Request().Service.SearchRooms(new() { ReservationId = reservation })).Data!;
        rows.Should().ContainSingle().Which.IsNonLodging.Should().BeTrue("màn chi tiết đơn dựa vào cờ này để không nhắc thiếu khách");
    }

    [Fact]
    public async Task DoiPhong_KhacKieuLuuTru_BiChanCaHaiChieu_CungKieuDuoc_DanhSachChiPhongCungKieu()
    {
        var (_, lodging) = _rig.SeedBooking("BK-2026-00004", roomId: _rig.Room101);
        var (_, hall) = _rig.SeedBooking("BK-2026-00005", roomId: _hall1, typeId: _hallType);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3 WHERE Id IN ({lodging}, {hall})");

        (await _rig.Request().Service.GetMoveRooms(lodging)).Data!.Rooms.Select(x => x.Code).Should().Equal("102");
        (await _rig.Request().Service.GetMoveRooms(hall)).Data!.Rooms.Select(x => x.Code).Should().Equal("HT2");

        var toHall = await _rig.Request().Service.ChangeRoom(Move(lodging, _rig.Room101, _hall2, "mv-1"));
        toHall.Status.Should().BeFalse();
        toHall.Message.Should().Be(ReservationEditRules.MsgAcrossLodging);
        toHall.Field.Should().Be("RoomId");

        var toLodging = await _rig.Request().Service.ChangeRoom(Move(hall, _hall1, _rig.Room102, "mv-2"));
        toLodging.Status.Should().BeFalse();
        toLodging.Message.Should().Be(ReservationEditRules.MsgAcrossLodging);
        _rig.Moves().Should().Be(0, "bị chặn thì không ghi gì");

        var r = _rig.Request();
        var sameKind = await r.Service.ChangeRoom(Move(hall, _hall1, _hall2, "mv-3"));
        sameKind.Status.Should().BeTrue(r.Errors + sameKind.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {hall} AND RoomId = {_hall2}").Should().Be(1);
    }

    [Fact]
    public async Task ChipChuaCoKhach_KhongTinhPhongKhongLuuTru()
    {
        var (hall, _) = _rig.SeedBooking("BK-2026-00006", roomId: _hall1, typeId: _hallType);
        (await _rig.Request().Service.GetRoomCounts(new() { ReservationId = hall })).Data!.NoGuest.Should().Be(0);
        (await _rig.Request().Service.SearchRooms(new() { ReservationId = hall, NoGuest = true })).Data!.Should().BeEmpty();

        var (lodging, _) = _rig.SeedBooking("BK-2026-00007", roomId: _rig.Room101);
        (await _rig.Request().Service.GetRoomCounts(new() { ReservationId = lodging })).Data!.NoGuest.Should().Be(1);
    }

    [Fact]
    public async Task DoiLoaiPhong_KhacKieuLuuTru_BiChanCaHaiChieu_CungKieuDuoc()
    {
        var hallType2 = _rig.Base.SeedRaw("RoomType", ("HotelId", 1), ("Code", "HN"), ("Name", "Hội trường nhỏ"), ("GuestNumber", 10), ("Order", 10), ("Status", 1), ("IsNonLodging", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, hallType2, "HN1");
        var (_, lodging) = _rig.SeedBooking("BK-2026-00008", roomId: _rig.Room101);
        var (_, hall) = _rig.SeedBooking("BK-2026-00009", roomId: _hall1, typeId: _hallType);
        var lodgingType = (int)_rig.Base.Count($"SELECT RoomTypeId FROM \"ReservationRoom\" WHERE Id = {lodging}");

        var toHall = await _rig.Request().Service.ChangeRoomType(ChangeType(lodging, _hallType, "rt-1"));
        toHall.Status.Should().BeFalse();
        toHall.Message.Should().Be(ReservationEditRules.MsgAcrossLodging);
        toHall.Field.Should().Be("RoomTypeId");

        var toLodging = await _rig.Request().Service.ChangeRoomType(ChangeType(hall, lodgingType, "rt-2"));
        toLodging.Status.Should().BeFalse();
        toLodging.Message.Should().Be(ReservationEditRules.MsgAcrossLodging);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE (Id = {lodging} AND RoomTypeId = {lodgingType} AND RoomId = {_rig.Room101}) OR (Id = {hall} AND RoomTypeId = {_hallType} AND RoomId = {_hall1})")
            .Should().Be(2, "bị chặn thì không ghi gì");

        var r = _rig.Request();
        var sameKind = await r.Service.ChangeRoomType(ChangeType(hall, hallType2, "rt-3"));
        sameKind.Status.Should().BeTrue(r.Errors + sameKind.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {hall} AND RoomTypeId = {hallType2}").Should().Be(1);
    }

    [Fact]
    public async Task TonTheoLoaiPhong_MangCoKhongLuuTru()
    {
        var rows = (await _rig.Request().Service.GetAvailability(new() { From = DateTime.Parse(Today), To = DateTime.Parse(Today).AddDays(1) })).Data!;

        rows.Should().ContainSingle(x => x.RoomTypeId == _hallType).Which.IsNonLodging.Should().BeTrue("hộp Đổi loại phòng lọc theo cờ này (R-06-04-34)");
        rows.Where(x => x.RoomTypeId != _hallType).Should().NotBeEmpty().And.OnlyContain(x => !x.IsNonLodging);
    }
}
