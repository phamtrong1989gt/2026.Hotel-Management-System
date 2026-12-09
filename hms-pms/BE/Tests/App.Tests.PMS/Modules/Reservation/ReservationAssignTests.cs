using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>Xếp phòng K04 (F-06-03, TX-02): ghi RoomId + dòng giá, ERR-STATE, ERR-ROOM (INV-15), phòng khác khách sạn / loại / ngừng sử dụng, thứ tự khoá. Đột biến đã chạy: bỏ kiểm trùng lịch ⇒ <c>PhongDangDuocGiu</c> đỏ.</summary>
public sealed class ReservationAssignTests : IDisposable
{
    private readonly ReservationRig _rig = new();

    private AssignRoomCommand Assign(int room, int roomId, int? expectedRoomId = null, string requestId = "as-1")
        => new() { ReservationRoomId = room, RoomId = roomId, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedRoomId = expectedRoomId, RequestId = requestId };

    [Fact]
    public async Task GanLanDau_GhiRoomIdVaDongGiaHieuLuc_PhatEv02_ThuTuKhoa()
    {
        var (reservation, room) = _rig.SeedBooking("BK-2026-00001");
        _rig.Base.SeedRaw("ReservationRoomPrice", ("ReservationRoomId", room), ("HotelId", 1), ("Date", ReservationRig.Text(ReservationRig.Today)), ("Price", "100000.0"), ("IsEffective", 1), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var r = _rig.Request();
        var result = await r.Service.AssignRoom(Assign(room, _rig.Room101));

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND RoomId = {_rig.Room101} AND UpdatedUser = {ReservationRig.ActorId}").Should().Be(1);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE RoomId = {_rig.Room101}").Should().Be(1, "dòng giá hiệu lực từ ngày hệ thống đổi RoomId (R-06-03-14)");
        r.Journal.Should().Equal($"date:65:tx=True", $"rooms:{_rig.Room101}:Exclusive", $"reservation:{reservation}", $"reservationRoom:{room}");   // A-146: Reservation TRƯỚC ReservationRoom (như K05 / K07 / Folio A-136)
        r.Events.Published.Should().ContainSingle(x => x.Event is ReservationRoomAssignedEvent).Which.InTransaction.Should().BeTrue();
        _rig.Base.Count("SELECT COUNT(*) FROM \"RoomMoveHistory\"").Should().Be(0, "gán khi Booked KHÔNG ghi RoomMoveHistory");
    }

    [Fact]
    public async Task ExpectedRoomIdLech_ErrState_VaDuocLuuTheoRequestId()
    {
        var (_, room) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101);
        var r = _rig.Request();
        var result = await r.Service.AssignRoom(Assign(room, _rig.Room102, expectedRoomId: _rig.Room102));

        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be("ERR-STATE");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND RoomId = {_rig.Room101}").Should().Be(1, "không đè im lặng");
        _rig.Requests().Should().Be(1, "ERR-STATE được lưu theo RequestId");
    }

    [Fact]
    public async Task PhongDangDuocGiuBoiDonKhac_ErrRoom_NeuBookingReference_KhongLuu()
    {
        _rig.SeedBooking("BK-2026-00009", roomId: _rig.Room101);
        var (_, room) = _rig.SeedBooking("BK-2026-00010");
        var r = _rig.Request();
        var result = await r.Service.AssignRoom(Assign(room, _rig.Room101));

        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be("ERR-ROOM");
        result.Message.Should().Contain("BK-2026-00009");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND RoomId IS NULL").Should().Be(1);
        _rig.Requests().Should().Be(0);
    }

    [Fact]
    public async Task PhongKhacKhachSan_KhacLoai_NgungSuDung_BiChanDungThuTu()
    {
        var (_, room) = _rig.SeedBooking("BK-2026-00001");
        (await _rig.Request().Service.AssignRoom(Assign(room, _rig.OtherRoom, requestId: "a1"))).Status.Should().BeFalse();

        var otherType = _rig.Base.SeedRoomType(1, "LP9", "Loại 9");
        var wrongType = _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, otherType, "109");
        (await _rig.Request().Service.AssignRoom(Assign(room, wrongType, requestId: "a2"))).Message.Should().Contain("không cùng loại");

        var inactive = _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, _rig.Type, "110", active: false);
        (await _rig.Request().Service.AssignRoom(Assign(room, inactive, requestId: "a3"))).Message.Should().Contain("đã ngừng sử dụng");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND RoomId IS NULL").Should().Be(1);
    }

    [Fact]
    public async Task PhongBiKhoaHieuLuc_BiChan()
    {
        var (_, room) = _rig.SeedBooking("BK-2026-00001");
        _rig.Base.SeedRaw("RoomBlock", ("HotelId", 1), ("RoomId", _rig.Room101), ("Type", 1), ("Reason", "hỏng điều hoà"), ("StartDate", ReservationRig.Text(ReservationRig.Today.AddDays(-1))), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var result = await _rig.Request().Service.AssignRoom(Assign(room, _rig.Room101));

        result.Status.Should().BeFalse();
        result.Message.Should().Contain("hỏng điều hoà");
    }

    [Fact]
    public async Task PhongTrongLienKe_BoPhongDangBiGiuVaPhongBiKhoa()
    {
        _rig.SeedBooking("BK-2026-00009", roomId: _rig.Room101);
        var (_, room) = _rig.SeedBooking("BK-2026-00010");
        var rooms = await _rig.Request().Service.GetEmptyRooms(room);

        rooms.Status.Should().BeTrue();
        rooms.Data.Rooms.Select(x => x.Code).Should().Equal("102");
    }

    public void Dispose() => _rig.Dispose();
}
