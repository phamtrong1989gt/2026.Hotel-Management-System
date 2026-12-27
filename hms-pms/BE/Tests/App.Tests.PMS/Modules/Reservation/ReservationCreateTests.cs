using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>Tạo đơn K01 (F-06-02, TX-01): ghi đủ, phạm vi khách sạn, trùng RequestId, thiếu giá, giới hạn, khoá. Đột biến đã chạy: bỏ kiểm khách sạn của đối tác ⇒ <c>DoiTacKhachSanKhac</c> đỏ; bỏ kiểm CF-10 ⇒ <c>VuotCF10</c> đỏ.</summary>
public sealed class ReservationCreateTests : IDisposable
{
    private readonly ReservationRig _rig = new();

    [Fact]
    public async Task TaoDon_GhiDonPhongDonVaGiaTungDem_PhatEv01TrongGiaoDich()
    {
        var r = _rig.Request();
        var result = await r.Service.CreateReservation(_rig.Create(rooms: 2, nights: 2), true);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        result.Data.BookingReference.Should().Be("BK-2026-00001");
        _rig.Reservations().Should().Be(1);
        _rig.ReservationRooms().Should().Be(2);
        _rig.Prices().Should().Be(4, "hai phòng của đơn × hai đêm");
        r.DayPrices.Calls.Should().Be(1, "VW-08 MỘT lần đọc theo KHOẢNG mỗi (loại phòng, nhóm) — dùng chung cho mọi phòng cùng loại (R-06-02-9; không N+1 theo đêm — review #28 đợt 2)");
        r.DayPrices.RangeCalls.Should().Be(1);
        _rig.Base.Count("SELECT COUNT(*) FROM \"ReservationRoom\" WHERE RoomId IS NULL AND Status = 1").Should().Be(2);
        r.Journal[0].Should().StartWith("date:").And.EndWith("tx=True", "khoá chia sẻ TimeSystem lấy TRƯỚC TIÊN và trong giao dịch");
        r.Events.Published.Should().ContainSingle(x => x.Event is ReservationCreatedEvent).Which.InTransaction.Should().BeTrue();
        _rig.Requests().Should().Be(1);
        _rig.Logs().Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task GuiLaiCungRequestId_TraDonCu_KhongTaoDonThuHai()
    {
        var r = _rig.Request();
        var first = await r.Service.CreateReservation(_rig.Create(), true);
        var again = await _rig.Request().Service.CreateReservation(_rig.Create(), true);

        again.Status.Should().BeTrue();
        again.Data.IsDuplicate.Should().BeTrue();
        again.Data.ResultCode.Should().Be("ERR-DUP");
        again.Data.ReservationId.Should().Be(first.Data.ReservationId);
        _rig.Reservations().Should().Be(1);
    }

    [Fact]
    public async Task ThieuGiaMotDem_ChanVaKhongGhiGi_KhongTieuSo_KhongLuuRequestId()
    {
        var r = _rig.Request();
        r.DayPrices.Missing.Add(ReservationRig.Today.AddDays(1));
        var result = await r.Service.CreateReservation(_rig.Create(nights: 2), true);

        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be("THIEU_GIA");
        result.Message.Should().Contain("Chưa có giá của loại phòng").And.Contain("22/11/2026");
        _rig.Reservations().Should().Be(0);
        _rig.ReservationRooms().Should().Be(0);
        r.Sequence.Calls.Should().Be(0, "lỗi thì KHÔNG tiêu số (DC-06)");
        _rig.Requests().Should().Be(0, "chỉ OK và ERR-STATE được lưu theo RequestId");
    }

    [Fact]
    public async Task GiaNhapTay_KhongBiChanVoiThieuBangGia_NhungThieuLyDoThiBiTuChoi()
    {
        var r = _rig.Request();
        r.DayPrices.Missing.Add(ReservationRig.Today.AddDays(0));
        var withoutReason = _rig.Create();
        withoutReason.Lines![0].UseManualPrice = true;
        withoutReason.Lines[0].ManualPrice = 700_000;
        (await r.Service.CreateReservation(withoutReason, true)).Message.Should().Be(ReservationRules.MsgManualReason);

        var ok = _rig.Create(requestId: "req-2");
        ok.Lines![0].UseManualPrice = true;
        ok.Lines[0].ManualPrice = 700_000;
        ok.Lines[0].ManualPriceReason = "Khách quen";
        (await _rig.Request().Service.CreateReservation(ok, true)).Status.Should().BeTrue();
        _rig.Base.Count("SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE IsNET = 1").Should().Be(2, "giá nhập tay luôn IsNET true (R-06-02-13)");
        _rig.Base.Count("SELECT COUNT(*) FROM \"ReservationRoom\" WHERE IsDefaultPrice = 0").Should().Be(1);
    }

    [Fact]
    public async Task ThieuCaDienThoaiVaEmail_ChanTruocKhiLayKhoa()
    {
        var r = _rig.Request();
        var command = _rig.Create();
        command.OrdererPhone = "  ";
        var result = await r.Service.CreateReservation(command, true);

        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be("ORDERER_CONTACT_REQUIRED");
        result.Message.Should().Be(ReservationRules.MsgOrdererContact);
        r.Journal.Should().BeEmpty("kiểm người đặt chạy TRƯỚC khi lấy khoá (R-06-02-18)");
        _rig.Reservations().Should().Be(0);
    }

    [Fact]
    public async Task DoiTacKhachSanKhac_BiTuChoiVaKhongGhiGi()
    {
        var r = _rig.Request();
        var command = _rig.Create();
        command.PartnerId = _rig.OtherPartner;
        var result = await r.Service.CreateReservation(command, true);

        result.Status.Should().BeFalse();
        _rig.Reservations().Should().Be(0);
        _rig.ReservationRooms().Should().Be(0);
    }

    [Fact]
    public async Task VuotCF10_ChanErrLimit()
    {
        var r = _rig.Request();
        _rig.Base.Execute("UPDATE \"Hotel\" SET MaxRoomsPerReservation = 3 WHERE Id = 1");
        var result = await r.Service.CreateReservation(_rig.Create(rooms: 4), true);

        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be("ERR-LIMIT");
        _rig.Reservations().Should().Be(0);
        _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, _rig.Type, "103");   // (decisions #95) loại cần đủ 3 phòng trống THẬT
        (await _rig.Request().Service.CreateReservation(_rig.Create(rooms: 3, requestId: "req-3"), true)).Status.Should().BeTrue("đúng bằng CF-10 thì tạo được");
    }

    [Fact]
    public async Task NgayNhanTruocNgayHeThong_VaTraKhongSauNhan_BiChan()
    {
        var r = _rig.Request();
        var early = _rig.Create();
        early.CheckInTime = ReservationRig.Today.AddDays(-1).AddHours(14);
        (await r.Service.CreateReservation(early, true)).Message.Should().Contain("Ngày nhận không được nhỏ hơn ngày hệ thống");

        var same = _rig.Create(requestId: "req-2");
        same.CheckOutTime = same.CheckInTime;
        (await _rig.Request().Service.CreateReservation(same, true)).Message.Should().Be(ReservationRules.MsgCheckOutDay);
    }

    [Fact]
    public async Task ChoKhoaQuaHan_ErrBusy_KhongLuuTheoRequestId()
    {
        var r = _rig.Request();
        r.Locks.TimeoutOnSystemDate = true;
        var result = await r.Service.CreateReservation(_rig.Create(), true);

        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be("ERR-BUSY");
        _rig.Requests().Should().Be(0);
        _rig.Reservations().Should().Be(0);
    }

    [Fact]
    public async Task OnlineCodeTrung_ChanKemMaDatPhongCuaDonDangGan()
    {
        var r = _rig.Request();
        var first = _rig.Create();
        first.OnlineCode = "OTA-1";
        (await r.Service.CreateReservation(first, true)).Status.Should().BeTrue();
        var second = _rig.Create(requestId: "req-2");
        second.OnlineCode = "OTA-1";
        var result = await _rig.Request().Service.CreateReservation(second, true);

        result.Status.Should().BeFalse();
        result.Message.Should().Contain("BK-2026-00001");
        _rig.Reservations().Should().Be(1);
    }

    [Fact]
    public async Task TamGiu_HoldUntilBiXoaKhiKhongTamGiu()
    {
        var r = _rig.Request();
        var command = _rig.Create();
        command.IsHold = false;
        command.HoldUntil = ReservationRig.Today.AddDays(1);
        (await r.Service.CreateReservation(command, true)).Status.Should().BeTrue();
        _rig.Base.Count("SELECT COUNT(*) FROM \"Reservation\" WHERE HoldUntil IS NOT NULL").Should().Be(0, "máy chủ đặt HoldUntil về trống khi IsHold false (R-06-02-24)");
    }

    public void Dispose() => _rig.Dispose();

}
