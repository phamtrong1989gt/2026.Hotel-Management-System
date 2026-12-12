using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// HỒI QUY đợt sửa 2026-12-11 (dev duyệt «có lỗi thì fix đi»): lỗi 6 (đóng ngày trước nửa đêm), 8 (huỷ theo lô còn số dư), 9 (giờ trả thật cho buồng phòng), 10 (hoàn tác trả trong ngày).
/// Mỗi ca ĐỎ trước khi sửa. Đồng hồ cố định đặt theo từng ca (collection «AppClockGlobal»).
/// </summary>
[Collection("AppClockGlobal")]
public sealed class ReservationFix20261211Tests : IDisposable
{
    private const string Today = "2026-11-21";
    private const int Customer = 700;
    private readonly ReservationBatchRig _batch = new();
    private readonly AppClockScope _clock = new(DateTimeKind.Local);

    private ReservationRig Rig => _batch.Rig;

    public ReservationFix20261211Tests() => SetNow(ReservationRig.Today.AddHours(15));

    public void Dispose()
    {
        _clock.Dispose();
        _batch.Dispose();
    }

    private static void SetNow(DateTime now) => AppClock.SetInstance(new FixedClock(now));

    private sealed class FixedClock(DateTime now) : IClock
    {
        public DateTime Now => now;
        public DateTime UtcNow => now.ToUniversalTime();
        public DateTimeKind Kind => DateTimeKind.Local;
    }

    private static string T(DateTime value) => ReservationRig.Text(value);

    /// <summary>Đồng hồ 20/11 23:30, ngày hệ thống đã sang 21/11 (đóng ngày trước nửa đêm).</summary>
    private static readonly DateTime BeforeMidnight = ReservationRig.Today.AddDays(-1).AddHours(23).AddMinutes(30);

    // ─────────── Lỗi 6 ───────────

    private CheckInCommand CheckIn(int room, string requestId, DateTime? actual = null) => new()
    {
        ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedRoomId = Rig.Room101, ExpectedDate = Today, AcknowledgedWarnings = true,
        ActualCheckInTime = actual, RequestId = requestId,
    };

    private (int Room, ReservationRequest Request) ReadyBooking()
    {
        var (_, room) = Rig.SeedBooking("BK-2026-00001", roomId: Rig.Room101);
        var r = Rig.Request();
        r.Customers.Add(1, Customer, "Trần Thị B");
        Rig.SeedGuest(room, Customer);
        return (room, r);
    }

    [Fact]
    public async Task Loi6_CheckInTruocNuaDem_GioNhanThucLaGioDongHo_NgayHeThongVanLaNgayMoi()
    {
        SetNow(BeforeMidnight);
        var (room, r) = ReadyBooking();

        var pre = await r.Service.GetCheckInPrecheck(room);
        var result = await r.Service.CheckIn(CheckIn(room, "ci-1"));

        pre.Data.DefaultActualCheckInTime.Should().Be(BeforeMidnight, "đồng hồ chưa tới ngày hệ thống ⇒ giờ thực = giờ đồng hồ thật");
        result.Status.Should().BeTrue(r.Errors + result.Message);
        Rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND ActualCheckInTime = '{T(BeforeMidnight)}' AND StatusDateSystem = '{Today}'").Should().Be(1);
    }

    [Fact]
    public async Task Loi6_GioNhapTay_CanTheoDongHoThat_SauGioHienTaiBiChan_GioTruocDoNhanDuoc()
    {
        SetNow(BeforeMidnight);
        var (room, r) = ReadyBooking();

        var future = await r.Service.CheckIn(CheckIn(room, "ci-f", BeforeMidnight.AddMinutes(15)));
        var yesterday = await r.Service.CheckIn(CheckIn(room, "ci-y", BeforeMidnight.AddDays(-1)));
        var earlier = await r.Service.CheckIn(CheckIn(room, "ci-ok", BeforeMidnight.AddHours(-2)));

        future.Message.Should().Be(ReservationActualTimeRules.MsgCheckInAfterNow);
        yesterday.Message.Should().Be(ReservationActualTimeRules.MsgCheckInBeforeToday);
        earlier.Status.Should().BeTrue(earlier.Message);
    }

    [Fact]
    public async Task Loi6_CheckOutTruocNuaDem_GioTraLaGioDongHo_KhongBiChanTruocNgayHeThong()
    {
        SetNow(BeforeMidnight);
        var start = ReservationRig.Today.AddDays(-1).AddHours(14);
        var (reservation, room) = Rig.SeedBooking("BK-2026-00002", roomId: Rig.Room101, checkIn: start, days: 1);
        Rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, ActualCheckInTime = '{T(start)}', StatusDateSystem = '{start:yyyy-MM-dd}' WHERE Id = {room}");
        Rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 3 WHERE Id = {reservation}");
        Rig.SeedPrice(room, start, 0, physicalRoom: Rig.Room101, status: 3);
        var r = Rig.Request();

        var pre = await r.Service.GetCheckOutPrecheck(room);
        var result = await r.Service.CheckOut(new CheckOutCommand
        {
            ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Checkin, ExpectedRoomId = Rig.Room101, ExpectedDate = Today, ActualCheckOutTime = BeforeMidnight.AddMinutes(-10), RequestId = "co-1",
        }, true);

        pre.Data.DefaultCheckOutTime.Should().Be(BeforeMidnight);
        result.Status.Should().BeTrue(r.Errors + result.Message);
        var published = r.Events.Published.Select(x => x.Event).OfType<ReservationRoomCheckedOutEvent>().Single();
        published.CheckedOutAt.Should().Be(BeforeMidnight, "Lỗi 9: buồng phòng nhận giờ máy thật của lúc trả");
    }

    [Fact]
    public async Task Loi6_LoCheckOut_GioChungSauGioDongHo_BiTuChoi()
    {
        SetNow(BeforeMidnight);
        var (reservation, room) = Rig.SeedBooking("BK-2026-00003", roomId: Rig.Room101);
        var (_, batch, _, _) = _batch.Request();

        var preview = await batch.Preview(new ReservationBatchRunCommand
        {
            ReservationId = reservation, OperationType = EReservationBatchOperation.CheckIn, ReservationRoomIds = [room], ActualCheckInTime = BeforeMidnight.AddMinutes(20), RequestId = "lo-1",
        }, ReservationBatchPermissions.All);

        preview.Status.Should().BeFalse();
        preview.Message.Should().Be(ReservationActualTimeRules.MsgCheckInAfterNow);
    }

    // ─────────── Lỗi 8 ───────────

    private static ReservationBatchRunCommand CancelRooms(int reservation, string requestId, params (int Room, decimal Fee)[] lines) => new()
    {
        ReservationId = reservation, OperationType = EReservationBatchOperation.Cancel, ReservationRoomIds = [.. lines.Select(x => x.Room)], Reason = "Khách báo huỷ", AcknowledgedWarnings = true,
        Fees = [.. lines.Where(x => x.Fee > 0).Select(x => new ReservationBatchFeeLine { ReservationRoomId = x.Room, Amount = x.Fee })], RequestId = requestId,
    };

    private long Fees() => Rig.Base.Count("SELECT COUNT(*) FROM \"Transaction\" WHERE BindingCode = 'CANCEL_FEE'");

    [Fact]
    public async Task Loi8_SoDuCongPhiKhac0_XemTruocChanDong_ChayKhongDeLaiPhi_PhiVuaCocThiHuyDuoc()
    {
        Rig.SeedBoundService("PHIHUY", "CANCEL_FEE");
        var (reservation, r1) = Rig.SeedBooking("BK-2026-00004");
        var r2 = Rig.SeedRoom(reservation);
        Rig.SeedTransaction(reservation, r1, r1, -500_000m, nature: 1, paymentKind: 1);   // cọc 500,000 ở Folio phòng 1
        var (_, batch, _, _) = _batch.Request();

        var preview = await batch.Preview(CancelRooms(reservation, "lo-p", (r1, 300_000m), (r2, 0m)), ReservationBatchPermissions.All);
        var run = await batch.Run(CancelRooms(reservation, "lo-r", (r1, 300_000m), (r2, 0m)), ReservationBatchPermissions.All);

        var row = preview.Data!.Rows.Single(x => x.ReservationRoomId == r1);
        row.Level.Should().Be(EReservationBatchRowLevel.Block, "−500,000 + phí 300,000 = −200,000 ⇒ cổng huỷ sẽ từ chối");
        row.Message.Should().Contain("200,000");
        run.Status.Should().BeTrue(run.Message);
        Fees().Should().Be(0, "huỷ không được thì không ghi phí");
        Rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {r1} AND Status = 1").Should().Be(1);

        var (_, again, _, _) = _batch.Request();
        var exact = await again.Run(CancelRooms(reservation, "lo-ok", (r1, 500_000m)), ReservationBatchPermissions.All);
        exact.Status.Should().BeTrue(exact.Message);
        Fees().Should().Be(1);
        Rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {r1} AND Status = 2").Should().Be(1);
    }

    [Fact]
    public async Task Loi8_PhongCuoi_CocBillChinhCongPhiKhac0_ChanDongCuoi()
    {
        Rig.SeedBoundService("PHIHUY", "CANCEL_FEE");
        var (reservation, r1) = Rig.SeedBooking("BK-2026-00005");
        var r2 = Rig.SeedRoom(reservation);
        Rig.SeedTransaction(reservation, null, null, -1_000_000m, nature: 1, paymentKind: 1);   // cọc đoàn ở bill chính
        var (_, batch, _, _) = _batch.Request();

        var preview = await batch.Preview(CancelRooms(reservation, "lo-p", (r1, 300_000m), (r2, 300_000m)), ReservationBatchPermissions.All);

        preview.Data!.Rows.Single(x => x.ReservationRoomId == r2).Level.Should().Be(EReservationBatchRowLevel.Block, "sau lô không còn phòng mở mà bill chính còn −400,000");
        preview.Data.Rows.Single(x => x.ReservationRoomId == r1).Level.Should().NotBe(EReservationBatchRowLevel.Block);
    }

    [Fact]
    public async Task Loi8_BillDoiGiuaLucXemTruocVaLucChay_KhongDeLaiPhi()
    {
        Rig.SeedBoundService("PHIHUY", "CANCEL_FEE");
        var (reservation, r1) = Rig.SeedBooking("BK-2026-00006");
        var r2 = Rig.SeedRoom(reservation);
        Rig.SeedTransaction(reservation, r1, r1, -100_000m, nature: 1, paymentKind: 1);
        Rig.SeedTransaction(reservation, r2, r2, -100_000m, nature: 1, paymentKind: 1);
        var (request, batch, _, _) = _batch.Request();
        request.Events.Reject = e =>
        {
            if (e is ReservationRoomCancelledEvent cancelled && cancelled.ReservationRoomId == r1)
            {
                // người khác vừa ghi thêm tiền vào Folio phòng 2 sau bước xem trước
                request.Db.Add(new Transaction
                {
                    HotelId = 1, ReservationId = reservation, FolioReservationRoomId = r2, UseReservationRoomId = r2, ServiceId = 1, ServiceName = "Nước", Page = 1, Price = 1_000m, Quantity = 1, Total = 1_000m,
                    TotalFirstTax = 1_000m, DateSystem = ReservationRig.Today, HasRealCash = true, CreatedDate = AppClock.Now,
                });
                request.Db.SaveChanges();
            }

            return null;
        };

        var run = await batch.Run(CancelRooms(reservation, "lo-r", (r1, 100_000m), (r2, 100_000m)), ReservationBatchPermissions.All);

        run.Status.Should().BeTrue(run.Message);
        Fees().Should().Be(1, "chỉ phòng 1 ghi phí; phòng 2 không huỷ được thì không ghi phí");
        Rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {r2} AND Status = 1").Should().Be(1);
    }

    // ─────────── Lỗi 10 ───────────

    private (int Reservation, int Room) Staying(string reference, DateTime planIn, int days, DateTime actualIn)
    {
        var (reservation, room) = Rig.SeedBooking(reference, roomId: Rig.Room101, checkIn: planIn, days: days);
        Rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, ActualCheckInTime = '{T(actualIn)}', StatusDateSystem = '{actualIn:yyyy-MM-dd}' WHERE Id = {room}");
        Rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 3 WHERE Id = {reservation}");
        for (var night = planIn.Date; night < planIn.Date.AddDays(days); night = night.AddDays(1))
            Rig.SeedPrice(room, night, 0, physicalRoom: Rig.Room101, status: 3);
        return (reservation, room);
    }

    private CheckOutCommand CheckOut(int room, string requestId, bool sameDay = false) => new()
    {
        ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Checkin, ExpectedRoomId = Rig.Room101, ExpectedDate = Today, SameDayCheckout = sameDay,
        EarlyDepartureReason = "Khách đổi kế hoạch", RequestId = requestId,
    };

    private UndoReservationRoomCommand Undo(int room, string requestId) => new()
    {
        ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Checkout, ExpectedRoomId = Rig.Room101, ExpectedDate = Today, Reason = "bấm nhầm", RequestId = requestId,
    };

    [Fact]
    public async Task Loi10_TraTrongNgay_HoanTac_KhoiPhucNgayTraVaDemDaCat()
    {
        SetNow(ReservationRig.Today.AddHours(9));
        var (_, room) = Staying("BK-2026-00007", ReservationRig.Today.AddHours(14), 2, ReservationRig.Today.AddHours(8));
        var r = Rig.Request();
        (await r.Service.CheckOut(CheckOut(room, "co-1", sameDay: true), true)).Status.Should().BeTrue(r.Errors);

        var again = Rig.Request();
        var undo = await again.Service.UndoCheckOut(Undo(room, "u-1"));

        undo.Status.Should().BeTrue(again.Errors + undo.Message);
        Rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND CheckOutTime = '{T(ReservationRig.Today.AddDays(2).AddHours(12))}'").Should().Be(1, "ngày trả dự kiến như trước khi trả");
        Rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND IsEffective = 1 AND Status = 3").Should().Be(2);
    }

    [Fact]
    public async Task Loi10_RoiSom_HoanTac_KhongKhoiPhucDemDaCatTuLanSuaTruoc()
    {
        var (_, room) = Staying("BK-2026-00008", ReservationRig.Today.AddDays(-1).AddHours(14), 3, ReservationRig.Today.AddDays(-1).AddHours(14));
        Rig.SeedPrice(room, ReservationRig.Today.AddDays(2), 0, effective: false, physicalRoom: Rig.Room101, status: 3);   // đêm cắt bởi lần rút ngày trước đó
        var r = Rig.Request();
        (await r.Service.CheckOut(CheckOut(room, "co-2"), true)).Status.Should().BeTrue(r.Errors);

        var undo = await Rig.Request().Service.UndoCheckOut(Undo(room, "u-2"));

        undo.Status.Should().BeTrue(undo.Message);
        Rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND CheckOutTime = '{T(ReservationRig.Today.AddDays(2).AddHours(12))}'").Should().Be(1);
        Rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND IsEffective = 0").Should().Be(1);
    }

    [Fact]
    public async Task Loi10_KhongConDemCat_NgayTraTruocGioNhan_LayNgayNhanCong1TheoGioChuan()
    {
        var (reservation, room) = Rig.SeedBooking("BK-2026-00009", roomId: Rig.Room101);
        Rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 4, ActualCheckInTime = '{Today} 08:00:00', ActualCheckOutTime = '{Today} 09:00:00', StatusDateSystem = '{Today}', "
            + $"PrevStatusDateSystem = '{Today}', CheckOutTime = '{Today} 12:00:00', StatusChangedAt = '{Today} 09:00:00' WHERE Id = {room}");
        Rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 4 WHERE Id = {reservation}");
        var r = Rig.Request();

        var undo = await r.Service.UndoCheckOut(Undo(room, "u-3"));

        undo.Status.Should().BeTrue(r.Errors + undo.Message);
        Rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND CheckOutTime = '{T(ReservationRig.Today.AddDays(1).AddHours(12))}'").Should().Be(1);
    }
}
