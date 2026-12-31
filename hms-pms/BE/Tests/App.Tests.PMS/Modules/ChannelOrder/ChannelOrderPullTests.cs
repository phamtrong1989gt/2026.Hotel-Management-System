using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Application.HotelLink;
using App.Tests.PMS.Modules.EInvoiceProvider;
using App.Tests.PMS.Modules.Reservation;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.Modules.ChannelOrder;

/// <summary>F-16-06: kéo đơn, chống trùng và thứ tự phiên bản, chế độ Chạy thử, «báo đã nhận», hai lượt chạy cùng lúc, xoá dữ liệu khách.</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class ChannelOrderPullTests : IDisposable
{
    private readonly ChannelOrderRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task DonMoi_VaoDatPhong_GiaNet_RoiMoiBaoDaNhan()
    {
        var result = await _rig.Pull(ChannelOrderRig.Booking());

        result.Outcome.Should().Be(ChannelPullOutcome.Done, result.Message);
        var order = _rig.Order();
        order.Status.Should().Be(EChannelOrderStatus.Applied, order.ReasonMessage);
        _rig.Rig.Reservations().Should().Be(1);
        _rig.Count("SELECT COUNT(*) FROM \"Reservation\" WHERE OnlineCode = 'HL-1'").Should().Be(1);
        _rig.Count("SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE IsNET = 1 AND CAST(Price AS REAL) = 1000000").Should().Be(2);
        _rig.Link.Acked.Should().Equal("HL-1");
        order = _rig.Order();
        order.AckState.Should().Be(EChannelAckState.Acked);
    }

    [Fact]
    public async Task KeoLai_CungNoiDung_HoacDaoThuTuDong_KhongTaoPhienBanMoi()
    {
        var booking = ChannelOrderRig.Booking();
        booking.Rooms!.Add(new HotelLinkBookingRoom { RoomId = "DLX", Quantity = 1, Adults = 1, RoomRate = booking.Rooms[0].RoomRate });
        await _rig.Pull(booking);

        var again = await _rig.Pull(booking);
        booking.Rooms.Reverse();
        booking.Rooms[0].RoomRate!.RatePerNights!.Reverse();
        var reordered = await _rig.Pull(booking);

        (again.NewOrders, reordered.NewOrders).Should().Be((0, 0));
        _rig.Orders().Should().Be(1);
        _rig.Rig.Reservations().Should().Be(1);
    }

    [Fact]
    public async Task ChayThu_ChiGhiHopThu_ChuyenChayThat_ThiApVaBao()
    {
        _rig.Rig.Base.Execute($"UPDATE \"ChannelConnection\" SET Mode = {(int)EChannelMode.Test}");
        await _rig.Pull(ChannelOrderRig.Booking());

        _rig.Order().Status.Should().Be(EChannelOrderStatus.TestOnly);
        _rig.Rig.Reservations().Should().Be(0);
        _rig.Link.Acked.Should().BeEmpty("Chạy thử không báo «đã nhận» (R-16-06-7)");

        _rig.Rig.Base.Execute($"UPDATE \"ChannelConnection\" SET Mode = {(int)EChannelMode.Live}");
        await _rig.Pull(ChannelOrderRig.Booking());

        _rig.Orders().Should().Be(1);
        _rig.Order().Status.Should().Be(EChannelOrderStatus.Applied);
        _rig.Link.Acked.Should().Equal("HL-1");
    }

    [Fact]
    public async Task LoaiPhongChuaGhep_KhongBaoDaNhan_GhepRoiThuLai_MoiBao()
    {
        await _rig.Pull(ChannelOrderRig.Booking(room: "SUITE"));

        var order = _rig.Order();
        (order.Status, order.ReasonCode).Should().Be((EChannelOrderStatus.NeedAction, ChannelOrderReasons.MissingRoomMap));
        _rig.Link.Acked.Should().BeEmpty("đơn chưa đọc được hết thì để kênh còn nhắc lại");

        var (zone, floor, suite) = _rig.Rig.Base.SeedBasics(1, "S");
        _rig.Rig.Base.SeedRoom(1, zone, floor, suite, "S01");
        var side = _rig.Side();
        side.Reservation.Db.Add(new ChannelRoomMap { HotelId = 1, ChannelRoomCode = "SUITE", RoomTypeId = suite, CreatedDate = ReservationRig.Today });
        side.Reservation.Db.SaveChanges();
        var retry = await _rig.Side().Service.Retry(new() { Id = order.Id });

        retry.Status.Should().BeTrue(retry.Message);
        retry.Data!.Status.Should().Be(EChannelOrderStatus.Applied, retry.Data.ReasonMessage);
        await _rig.Pull();
        _rig.Link.Acked.Should().Equal("HL-1");
    }

    [Fact]
    public async Task DonHong_KhongChanDonKhac()
    {
        var unknown = ChannelOrderRig.Booking("HL-LA", "Weird");
        var noCode = ChannelOrderRig.Booking(" ");
        var broken = ChannelOrderRig.Booking("HL-HONG");
        broken.Rooms = null;

        var result = await _rig.Pull(unknown, noCode, broken, ChannelOrderRig.Booking("HL-TOT"));

        result.Outcome.Should().Be(ChannelPullOutcome.Done);
        _rig.Order("HL-TOT").Status.Should().Be(EChannelOrderStatus.Applied);
        _rig.Order("HL-HONG").ReasonCode.Should().Be(ChannelOrderReasons.InvalidData);
        _rig.Orders().Should().Be(3, "đơn thiếu mã không ghi được; loại thông báo lạ của mã mới vào «Cần xử lý»");
        _rig.Order("HL-LA").Status.Should().Be(EChannelOrderStatus.NeedAction);
        (await _rig.Side().States.GetAsync())!.LastPullMessage.Should().Contain("HL-LA");
    }

    [Fact]
    public async Task HaiLuotCungLuc_LuotSauBaoDangKeo_KhongTaoHaiLan()
    {
        ChannelPullResult? second = null;
        _rig.Link.WhileFetching = async () => second = await _rig.Side().Runner.RunAsync(EChannelReceivedVia.Manual);

        var first = await _rig.Pull(ChannelOrderRig.Booking());

        second!.Outcome.Should().Be(ChannelPullOutcome.Busy);
        second.Message.Should().Be(ChannelPullRunner.MsgBusy);
        first.Outcome.Should().Be(ChannelPullOutcome.Done);
        _rig.Link.Fetches.Should().Be(1);
        _rig.Rig.Reservations().Should().Be(1);
    }

    [Theory]
    [InlineData("UPDATE \"ChannelConnection\" SET PropertyCode = 'P2'")]
    [InlineData("UPDATE \"ChannelConnection\" SET Mode = 1")]
    [InlineData("UPDATE \"Hotel\" SET ChannelSyncEnabled = 0 WHERE Id = 1")]
    public async Task DoiCauHinhGiuaLucCho_KhongGhiDon_KhongBao(string change)
    {
        if (change.Contains("Mode", StringComparison.Ordinal))
            change = $"UPDATE \"ChannelConnection\" SET Mode = {(int)EChannelMode.Test}";
        _rig.Link.WhileFetching = () => { _rig.Rig.Base.Execute(change); return Task.CompletedTask; };

        var result = await _rig.Pull(ChannelOrderRig.Booking());

        result.Message.Should().Be(ChannelPullRunner.MsgSettingsChanged);
        _rig.Orders().Should().Be(0);
        _rig.Link.Acked.Should().BeEmpty();
    }

    [Fact]
    public async Task KeoLoi_VanApDonDangCho()
    {
        await _rig.Pull(ChannelOrderRig.Booking());
        _rig.Rig.Base.Execute($"UPDATE \"ChannelOrder\" SET Status = {(int)EChannelOrderStatus.Pending}, NextAttemptAt = NULL");
        _rig.Link.FetchError = HotelLinkErrorKind.TamThoi;

        var result = await _rig.Pull();

        result.Outcome.Should().Be(ChannelPullOutcome.Failed);
        _rig.Order().Status.Should().Be(EChannelOrderStatus.Applied);
        _rig.Rig.Reservations().Should().Be(1, "áp lại không tạo đặt phòng thứ hai");
        _rig.BookedRooms().Should().Be(1);
    }

    [Fact]
    public async Task XoaDuLieuKhach_SauKhiTraPhongQua30Ngay()
    {
        await _rig.Pull(ChannelOrderRig.Booking("HL-CU"), ChannelOrderRig.Booking("HL-MOI"));
        _rig.Rig.Base.Execute($"UPDATE \"ChannelOrder\" SET DepartureDate = '{ReservationRig.Today.AddDays(-31):yyyy-MM-dd HH:mm:ss}' WHERE ChannelOrderCode = 'HL-CU'");
        _rig.Rig.Base.Execute($"UPDATE \"ChannelOrder\" SET DepartureDate = '{ReservationRig.Today.AddDays(-30):yyyy-MM-dd HH:mm:ss}' WHERE ChannelOrderCode = 'HL-MOI'");

        (await _rig.Side().Cleaner.ClearExpiredAsync()).Should().Be(1);

        var old = _rig.Order("HL-CU");
        old.GuestName.Should().BeNull();
        old.Content.Should().NotContain("0903111222").And.NotContain("khach@example.com").And.NotContain("Trần");
        old.PersonalDataClearedAt.Should().NotBeNull();
        _rig.Order("HL-MOI").GuestName.Should().NotBeNull();
        (await _rig.Side().Cleaner.ClearExpiredAsync()).Should().Be(0);
    }
}
