using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>Check-in K05 (F-06-05, TX-03): thứ tự kiểm CHẶN (dừng ở lỗi đầu), ERR-DAY / ERR-STATE, ghi đủ cột, đơn tính lại trạng thái, CMD-09 sau commit. Đột biến đã chạy: bỏ kiểm tạm giữ ⇒ <c>DonTamGiu</c> đỏ.</summary>
public sealed class ReservationCheckInTests : IDisposable
{
    private const int Customer = 500;
    private readonly ReservationRig _rig = new();

    private CheckInCommand CheckIn(int room, int? roomId, string requestId = "ci-1", string? date = null, bool ack = true, List<int>? consent = null)
        => new() { ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedRoomId = roomId, ExpectedDate = date ?? "2026-11-21", AcknowledgedWarnings = ack, ConsentCustomerIds = consent, RequestId = requestId };

    private (int Reservation, int Room, ReservationRequest Request) ReadyBooking(string reference = "BK-2026-00001", bool hold = false, bool guest = true)
    {
        var (reservation, room) = _rig.SeedBooking(reference, roomId: _rig.Room101, hold: hold);
        var r = _rig.Request();
        r.Customers.Add(1, Customer, "Trần Thị B");
        if (guest)
            _rig.SeedGuest(room, Customer);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Adults = 1 WHERE Id = {room}");
        return (reservation, room, r);
    }

    [Fact]
    public async Task CheckIn_GhiDuCot_TinhLaiTrangThaiDon_PhatEv03_KhongDienUpdatedDateCuaDon()
    {
        var (reservation, room, r) = ReadyBooking();
        var result = await r.Service.CheckIn(CheckIn(room, _rig.Room101));

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 3 AND ActualCheckInTime IS NOT NULL AND StatusDateSystem = '2026-11-21' AND StatusChangedAt IS NOT NULL AND UpdatedUser = {ReservationRig.ActorId}").Should().Be(1);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"Reservation\" WHERE Id = {reservation} AND Status = 3 AND UpdatedDate IS NULL").Should().Be(1, "đơn Checkin, KHÔNG điền UpdatedDate (R-06-05-30)");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND Status = 3").Should().Be(2, "ghi dòng giá hai đêm còn lại");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomCustomer\" WHERE ReservationRoomId = {room} AND CheckInTime = (SELECT ActualCheckInTime FROM \"ReservationRoom\" WHERE Id = {room})").Should().Be(1);
        r.Events.Published.Should().ContainSingle(x => x.Event is ReservationRoomCheckedInEvent).Which.InTransaction.Should().BeTrue();
        r.Journal.Should().Equal("date:65:tx=True", $"rooms:{_rig.Room101}:Shared", $"reservation:{reservation}", $"reservationRoom:{room}");
    }

    [Fact]
    public async Task ThuTuKiemChan_ChiHienLoiDau()
    {
        // Phòng-đơn VỪA thiếu phòng VỪA thuộc đơn tạm giữ: lỗi đầu là «Bạn chưa chọn phòng cho đơn».
        var (_, noRoom) = _rig.SeedBooking("BK-2026-00002", hold: true);
        var r = _rig.Request();
        (await r.Service.CheckIn(CheckIn(noRoom, null, "c1"))).Data.ResultCode.Should().Be("ROOM_REQUIRED");

        var (_, held, held1) = ReadyBooking("BK-2026-00003", hold: true);
        (await held1.Service.CheckIn(CheckIn(held, _rig.Room101, "c2"))).Data.ResultCode.Should().Be("DON_TAM_GIU");

        var (_, late) = _rig.SeedBooking("BK-2026-00004", roomId: _rig.Room102, checkIn: ReservationRig.Today.AddDays(1).AddHours(14));
        var wrongDay = await _rig.Request().Service.CheckIn(CheckIn(late, _rig.Room102, "c3"));
        wrongDay.Data.ResultCode.Should().Be("CHECKIN_DATE_MISMATCH");
        _rig.Base.Count("SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Status = 3").Should().Be(0, "kiểm chặn KHÔNG đổi gì");
    }

    [Fact]
    public async Task ChuaCoKhach_VaKhachThieuGiayTo_BiChanKhongNeuSoGiayTo()
    {
        var (_, room, r) = ReadyBooking(guest: false);
        var none = await r.Service.CheckIn(CheckIn(room, _rig.Room101, "c1"));
        none.Data.ResultCode.Should().Be("THIEU_KHACH");

        r.Customers.Add(1, 501, "Lê Văn C", card: null, type: null);
        _rig.SeedGuest(room, 501);
        var missing = await r.Service.CheckIn(CheckIn(room, _rig.Room101, "c2"));
        missing.Data.ResultCode.Should().Be("THIEU_GIAY_TO");
        missing.Message.Should().Contain("Lê Văn C").And.Contain("thiếu số và loại giấy tờ").And.NotContain("079123456789");
    }

    [Fact]
    public async Task NgayHeThongDoi_ErrDay_KhongLuu_VaStateLech_ErrStateLuu()
    {
        var (_, room, r) = ReadyBooking();
        var day = await r.Service.CheckIn(CheckIn(room, _rig.Room101, "c1", date: "2026-11-20"));
        day.Data.ResultCode.Should().Be("ERR-DAY");
        day.Data.SystemDate.Should().Be(ReservationRig.Today);
        _rig.Requests().Should().Be(0);

        var state = await _rig.Request().Service.CheckIn(CheckIn(room, _rig.Room102, "c2"));
        state.Data.ResultCode.Should().Be("ERR-STATE");
        _rig.Requests().Should().Be(1);
    }

    [Fact]
    public async Task ThieuGiaDemConLai_Chan_KhongDoiTrangThai()
    {
        var (_, room, r) = ReadyBooking();
        r.DayPrices.Missing.Add(ReservationRig.Today.AddDays(1));
        var result = await r.Service.CheckIn(CheckIn(room, _rig.Room101));

        result.Data.ResultCode.Should().Be("THIEU_GIA");
        _rig.Base.Count("SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Status = 3").Should().Be(0);
        _rig.Prices().Should().Be(0);
    }

    [Fact]
    public async Task CanhBaoMem_ChuaXacNhan_KhongGhiGi_DaXacNhanThiGhi()
    {
        var (_, room, r) = ReadyBooking();
        var refused = await r.Service.CheckIn(CheckIn(room, _rig.Room101, "c1", ack: false));
        refused.Data.ResultCode.Should().Be("CONFIRM_REQUIRED");
        refused.Message.Should().Contain("chưa sạch");
        _rig.Base.Count("SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Status = 3").Should().Be(0);

        var precheck = await r.Service.GetCheckInPrecheck(room);
        precheck.Data.CanCheckIn.Should().BeTrue();
        precheck.Data.Warnings.Should().NotBeEmpty();
        (await r.Service.CheckIn(CheckIn(room, _rig.Room101, "c2", ack: true))).Status.Should().BeTrue();
    }

    [Fact]
    public async Task GuiLaiCungRequestId_KhongCheckInLanHai()
    {
        var (_, room, r) = ReadyBooking();
        (await r.Service.CheckIn(CheckIn(room, _rig.Room101))).Status.Should().BeTrue();
        var again = await _rig.Request().Service.CheckIn(CheckIn(room, _rig.Room101));

        again.Status.Should().BeTrue();
        again.Data.IsDuplicate.Should().BeTrue();
        again.Data.ResultCode.Should().Be("ERR-DUP");
    }

    [Fact]
    public async Task TickDongY_GoiCmd09EmailRoiSmsSauKhiGhi_LoiKhongHoanTac()
    {
        var (_, room, r) = ReadyBooking();
        r.CustomerCommands.FailConsent = true;
        var result = await r.Service.CheckIn(CheckIn(room, _rig.Room101, consent: [Customer]));

        result.Status.Should().BeTrue("lỗi CMD-09 KHÔNG hoàn tác Check-in");
        _rig.Base.Count("SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Status = 3").Should().Be(1);
        r.CustomerCommands.Consents.Should().ContainSingle("lệnh Email lỗi thì không gọi SMS").Which.Channel.Should().Be(ENotificationChannel.Email);
        result.Data.ConsentMessages.Should().ContainSingle().Which.Should().Contain("Trần Thị B");
    }

    public void Dispose() => _rig.Dispose();
}
