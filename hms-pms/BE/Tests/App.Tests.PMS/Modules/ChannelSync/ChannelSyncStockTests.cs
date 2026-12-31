using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelLink;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.ChannelOrder;
using App.Tests.PMS.Modules.EInvoiceProvider;
using App.Tests.PMS.Modules.Reservation;
using App.Tests.PMS.Modules.RoomType;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Application;
using PTCore.Domain.Core;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.ChannelSync;

/// <summary>Giữ chỗ của đơn chưa vào đặt phòng, lượt kéo chưa đủ đơn, xếp hàng đẩy lại và nhật ký lặp (#51, điểm 14–19).</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class ChannelSyncStockTests
{
    private static List<(int Night, int Rooms)> Holds(ChannelSyncRig rig)
        => rig.Base.Side().Holds.GetAsync(ChannelSyncRig.Day(0), ChannelSyncRig.Day(6)).GetAwaiter().GetResult()
            .Select(x => ((int)(x.Night.Date - ChannelSyncRig.Today).TotalDays, x.Rooms)).OrderBy(x => x.Item1).ToList();

    private static void MissingDefaults(ChannelSyncRig rig) => rig.Sql("UPDATE \"ChannelConnection\" SET PartnerId = NULL");

    private static List<string> Queued(ChannelSyncRig rig)
        => rig.Rows("SELECT DateFrom || '..' || DateTo FROM \"ChannelChange\" WHERE SourceEventCode = 'DON-KENH' ORDER BY Id");

    private static string Span(int from, int to) => $"{ChannelSyncRig.Night(from):yyyy-MM-dd}..{ChannelSyncRig.Night(to):yyyy-MM-dd}";

    private static (long Ok, string Message, long CaughtUp) Pulled(ChannelSyncRig rig)
        => (rig.Count("SELECT COALESCE(LastPullOk, -1) FROM \"ChannelConnectionState\""),
            rig.Rows("SELECT COALESCE(LastPullMessage, '') FROM \"ChannelConnectionState\"").Single(),
            rig.Count("SELECT FirstLivePullDone FROM \"ChannelConnectionState\""));

    private static void LastPulled(ChannelSyncRig rig, int daysAgo, bool ok)
        => rig.Sql($"UPDATE \"ChannelConnectionState\" SET LastPullAt = '{ReservationRig.Text(DateTime.Now.AddDays(-daysAgo))}', LastPullOk = {(ok ? 1 : 0)}, FirstLivePullDone = 1");

    private static int LookedBack(ChannelSyncRig rig)
        => DateOnly.FromDateTime(DateTime.Now).DayNumber - rig.Base.Link.Requests.Last(x => x.Filter == HotelLinkDateFilter.LastModifiedDate).From.DayNumber;

    // ── 14. Giữ chỗ = phần đơn đòi trừ phần đặt phòng cùng mã đang giữ ──

    [Fact]
    public async Task DatPhongDaHuy_DonMoLai_GiuDuChoCaDon()
    {
        using var rig = new ChannelSyncRig();
        await rig.Base.Pull(ChannelOrderRig.Booking());
        Holds(rig).Should().BeEmpty();
        await rig.Base.Pull(ChannelOrderRig.Booking(type: "Cancelled"));
        rig.Base.BookedRooms().Should().Be(0);

        await rig.Base.Pull(ChannelOrderRig.Booking());

        rig.Base.Order().ReasonCode.Should().Be(ChannelOrderReasons.Cancelled);
        rig.Base.Order().ReasonMessage.Should().Be("Đơn đã huỷ, kênh gửi lại. Kiểm tra với kênh, chưa có đặt phòng thì tự tạo");
        Holds(rig).Should().Equal((1, 1), (2, 1));
    }

    [Fact]
    public async Task DonSuaGiaHanDangVuong_ChiGiuDemThemVaPhongThem()
    {
        using var rig = new ChannelSyncRig();
        await rig.Base.Pull(ChannelOrderRig.Booking());
        MissingDefaults(rig);

        await rig.Base.Pull(ChannelOrderRig.Booking(type: "Modified", nights: 3));
        rig.Base.Order().Status.Should().Be(EChannelOrderStatus.NeedAction);
        Holds(rig).Should().Equal((3, 1));

        await rig.Base.Pull(ChannelOrderRig.Booking(type: "Modified", nights: 3, quantity: 2));
        Holds(rig).Should().Equal((1, 1), (2, 1), (3, 2));
    }

    // ── 15. Đơn không đọc được không làm hỏng cả luồng; chỉ đơn không ghi nổi mới chặn ──

    private static void RefuseInsert(ChannelSyncRig rig, string code, string when = "1 = 1")
        => rig.Sql($"CREATE TRIGGER \"Hong_{code.Replace("-", "")}\" BEFORE INSERT ON \"ChannelOrder\" WHEN NEW.ChannelOrderCode = '{code}' AND {when} BEGIN SELECT RAISE(ABORT, 'hong'); END");

    private static Task<ChannelPullResult> PullOnly(ChannelSyncRig rig, params HotelLinkBooking[] bookings) => rig.Base.Pull(bookings);

    [Fact]
    public async Task DonKhongGhiDuoc_VaoCanXuLy_LuotVanDat_KeoLaiKhongThemDong()
    {
        using var rig = new ChannelSyncRig();
        RefuseInsert(rig, "HL-HONG", "NEW.RoomCount > 0");

        var result = await PullOnly(rig, ChannelOrderRig.Booking("HL-HONG"), ChannelOrderRig.Booking("HL-TOT"));

        result.Outcome.Should().Be(ChannelPullOutcome.Done);
        rig.Base.Order("HL-TOT").Status.Should().Be(EChannelOrderStatus.Applied);
        var broken = rig.Base.Order("HL-HONG");
        (broken.Status, broken.ReasonCode, broken.ReasonMessage, broken.RoomCount, broken.TotalAmount)
            .Should().Be((EChannelOrderStatus.NeedAction, ChannelOrderReasons.InvalidData, ChannelOrderReasons.MsgUnreadable, 0, 0m));
        Pulled(rig).Ok.Should().Be(1);

        await PullOnly(rig, ChannelOrderRig.Booking("HL-HONG"), ChannelOrderRig.Booking("HL-TOT"));
        rig.Base.Orders().Should().Be(2);
    }

    [Fact]
    public async Task BanToiGianCungKhongGhiDuoc_LuotKeoHong_ChuaTinhKeoBu()
    {
        using var rig = new ChannelSyncRig();
        rig.Sql("UPDATE \"ChannelConnectionState\" SET FirstLivePullDone = 0");
        RefuseInsert(rig, "HL-1");

        var result = await PullOnly(rig, ChannelOrderRig.Booking());

        result.Outcome.Should().Be(ChannelPullOutcome.Failed);
        Pulled(rig).Should().Be((0L, ChannelPullRunner.MsgUnread(1), 0L));

        rig.Enqueue(rig.Type, 0, 0);
        rig.DueAgain();
        var auto = await rig.Side().Auto.RunAsync(ChannelSyncClock.Now.AddSeconds(5), null);
        (auto.Ran, auto.PullFailing).Should().Be((false, true));
        rig.Link.Saves.Should().BeEmpty();
    }

    [Fact]
    public async Task BanMoiKhongDocDuoc_GiuNguyenChoCuaBanDangVuong_ThuLaiKhongTuAp()
    {
        using var rig = new ChannelSyncRig();
        MissingDefaults(rig);
        await PullOnly(rig, ChannelOrderRig.Booking());
        RefuseInsert(rig, "HL-1", "NEW.RoomCount > 1");

        await PullOnly(rig, ChannelOrderRig.Booking(type: "Modified", quantity: 2));

        var order = rig.Base.Order();
        order.ReasonMessage.Should().Be(ChannelOrderReasons.MsgUnreadable);
        Holds(rig).Should().Equal((1, 1), (2, 1));

        await rig.Base.Side().Service.Retry(new() { Id = order.Id });
        rig.Base.Order().ReasonMessage.Should().Be(ChannelOrderReasons.MsgUnreadable);
        rig.Base.BookedRooms().Should().Be(0);
    }

    [Fact]
    public async Task DaBoQua_XenGiuaMotBanKhongDocDuoc_BanSuaSauVanHoiNguoi()
    {
        using var rig = new ChannelSyncRig();
        MissingDefaults(rig);
        await PullOnly(rig, ChannelOrderRig.Booking());
        await rig.Base.Side().Service.Ignore(new() { Id = rig.Base.Order().Id, Reason = "đơn thử" });
        rig.Sql($"UPDATE \"ChannelConnection\" SET PartnerId = {rig.Base.Rig.Partner}");
        RefuseInsert(rig, "HL-1", "NEW.RoomCount > 1");

        await PullOnly(rig, ChannelOrderRig.Booking(type: "Modified", quantity: 2));
        rig.Base.Order().ReasonMessage.Should().Be(ChannelOrderReasons.MsgUnreadable);
        await PullOnly(rig, ChannelOrderRig.Booking(type: "Modified"));

        (rig.Base.Order().Status, rig.Base.Order().ReasonCode).Should().Be((EChannelOrderStatus.NeedAction, ChannelOrderReasons.IgnoredBefore));
        rig.Base.BookedRooms().Should().Be(0);
    }

    [Fact]
    public async Task NoiDungDaCoTrongHopThu_GhiLaiHong_KhongDeBanHongLenDon()
    {
        using var rig = new ChannelSyncRig();
        await PullOnly(rig, ChannelOrderRig.Booking(type: "Modified"));
        await PullOnly(rig, ChannelOrderRig.Booking(type: "Modified", quantity: 2));
        RefuseInsert(rig, "HL-1", "NEW.RoomCount = 1");

        var result = await PullOnly(rig, ChannelOrderRig.Booking(type: "Modified"));

        result.Outcome.Should().Be(ChannelPullOutcome.Failed);
        rig.Base.Orders().Should().Be(2);
        rig.Base.Order().Status.Should().Be(EChannelOrderStatus.Applied);
    }

    [Fact]
    public async Task LoaiThongBaoLa_MaMoiVaoCanXuLyVaGiuCho_MaDaCoChiGhiNhatKy()
    {
        using var rig = new ChannelSyncRig();

        (await PullOnly(rig, ChannelOrderRig.Booking(type: "Lạ"))).Outcome.Should().Be(ChannelPullOutcome.Done);

        var order = rig.Base.Order();
        (order.Status, order.ReasonMessage).Should().Be((EChannelOrderStatus.NeedAction, ChannelOrderReasons.MsgUnknownType("Lạ")));
        Holds(rig).Should().Equal((1, 1), (2, 1));
        await rig.Base.Side().Service.Retry(new() { Id = order.Id });
        rig.Base.BookedRooms().Should().Be(0, "loại thông báo lạ thì người xử lý, không tự tạo đặt phòng");

        await PullOnly(rig, ChannelOrderRig.Booking(type: "Lạ"), ChannelOrderRig.Booking("HL-2"), ChannelOrderRig.Booking("HL-2", "Kiểu khác"));
        rig.Base.Orders().Should().Be(2);
        rig.Base.Order("HL-2").Status.Should().Be(EChannelOrderStatus.Applied);
        rig.Logs("Message LIKE '%HL-2%'").Should().Be(1);
        Pulled(rig).Ok.Should().Be(1);
    }

    [Fact]
    public async Task ThieuMaDon_LuotVanDat_CoDongNhatKyLoiMotGioMotLan()
    {
        using var rig = new ChannelSyncRig();

        (await PullOnly(rig, ChannelOrderRig.Booking(code: ""))).Outcome.Should().Be(ChannelPullOutcome.Done);
        await PullOnly(rig, ChannelOrderRig.Booking(code: ""));

        Pulled(rig).Ok.Should().Be(1);
        rig.Logs($"Result = {(int)EChannelSyncResult.Failed}").Should().Be(1);
        rig.Base.Orders().Should().Be(0);
    }

    // ── 16. Kéo lùi và bật lại công tắc ──

    [Theory]
    [InlineData(10, 10)]
    [InlineData(1, 3)]
    [InlineData(100, 60)]
    public async Task KeoLuiTheoMocXaHon_TranSauMuoiNgay(int daysAgo, int expected)
    {
        using var rig = new ChannelSyncRig();
        LastPulled(rig, daysAgo, ok: true);

        await rig.Base.Pull();

        LookedBack(rig).Should().Be(expected);
    }

    [Theory]
    [InlineData(0, 3)]
    [InlineData(10, 10)]
    public async Task KeoHong_GiuMocDatCu_LuotSauLuiDungTuMocDo(int daysAgo, int expected)
    {
        using var rig = new ChannelSyncRig();
        LastPulled(rig, daysAgo, ok: true);
        var before = rig.Rows("SELECT LastPullAt || '|' || COALESCE(LastPullOrders, -1) FROM \"ChannelConnectionState\"");

        rig.Base.Link.FetchError = HotelLinkErrorKind.TamThoi;
        await rig.Base.Pull();
        rig.Rows("SELECT LastPullAt || '|' || COALESCE(LastPullOrders, -1) FROM \"ChannelConnectionState\"").Should().Equal(before);
        Pulled(rig).Ok.Should().Be(0);

        rig.Base.Link.FetchError = null;
        await rig.Base.Pull();
        LookedBack(rig).Should().Be(expected);
    }

    [Fact]
    public async Task BatLaiCongTacKhiChayThat_KeoBuLai_ChuaKeoBuThiDayTayKhongTang()
    {
        using var rig = new ChannelSyncRig();
        LastPulled(rig, 2, ok: true);
        rig.Sql($"UPDATE \"Hotel\" SET ChannelSyncChangedAt = '{ReservationRig.Text(DateTime.Now.AddDays(-1))}' WHERE Id = 1");
        rig.Hold("DLX", 0, 0);

        var push = await rig.Side().Service.Push(ChannelSyncRig.Cells(rig.Type, (0, 1)));
        push.Data!.Cells.Single().Message.Should().Be(ChannelPushRules.MsgNoIncrease);

        await rig.Base.Pull();
        rig.Base.Link.Requests.Select(x => x.Filter).Should().Contain(HotelLinkDateFilter.CheckOut);
        rig.Count("SELECT FirstLivePullDone FROM \"ChannelConnectionState\"").Should().Be(1);

        await rig.Base.Pull();
        rig.Base.Link.Requests.Count(x => x.Filter == HotelLinkDateFilter.CheckOut).Should().Be(1, "công tắc không đổi thì chỉ kéo bù một lần");
    }

    // ── 17. Giữ và nhả chỗ thì xếp hàng đẩy lại ──

    [Fact]
    public async Task DonVuongVaBoQua_DeuXepDemCuaDon()
    {
        using var rig = new ChannelSyncRig();
        MissingDefaults(rig);
        await rig.Base.Pull(ChannelOrderRig.Booking());
        Queued(rig).Should().Equal(Span(1, 2));

        (await rig.Base.Side().Service.Ignore(new() { Id = rig.Base.Order().Id, Reason = "trùng" })).Status.Should().BeTrue();

        Queued(rig).Should().Equal(Span(1, 2), Span(1, 2));
    }

    [Fact]
    public async Task BanHuyThayDonDangVuong_XepDemVuaNha_DonVuongNgayKhiNhanCungXep()
    {
        using var rig = new ChannelSyncRig();
        MissingDefaults(rig);
        await rig.Base.Pull(ChannelOrderRig.Booking(nights: 3));
        var before = Queued(rig).Count;

        rig.Base.Link.Bookings = [ChannelOrderRig.Booking(type: "Cancelled", nights: 1)];
        rig.Sql("UPDATE \"Hotel\" SET ChannelSyncEnabled = 1 WHERE Id = 1");
        await rig.Base.Side().Runner.RunAsync(EChannelReceivedVia.Schedule);

        Queued(rig).Skip(before).Should().Contain(Span(1, 3), "đêm của bản bị thay phải được đẩy lại");
    }

    [Fact]
    public async Task ChayThu_KhongXep()
    {
        using var rig = new ChannelSyncRig();
        rig.Sql("UPDATE \"ChannelConnection\" SET Mode = 0");

        await rig.Base.Pull(ChannelOrderRig.Booking(code: "HL-3"));

        Queued(rig).Should().BeEmpty();
    }

    // ── 18. Ngừng dùng / dùng lại loại phòng ──

    [Fact]
    public async Task DoiTrangThaiLoaiPhong_XepLoaiDo_SuaKhacKhongXep()
    {
        using var rig = new RoomTypeServiceRig();
        var id = await rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "SUP");

        await rig.Request(RoomTypeServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [id] });
        await rig.Request(RoomTypeServiceRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [id] });
        rig.ChannelStock.RoomTypes.Should().Equal(id, id);

        var rename = await rig.Request(RoomTypeServiceRig.Dept1).EditStamped(new EditRoomTypeCommand { Id = id, Code = "SUP", Name = "Tên khác", GuestNumber = 2, Order = 1, Status = true });
        rename.Status.Should().BeTrue(rename.Message);
        rig.ChannelStock.RoomTypes.Should().HaveCount(2);

        var stop = await rig.Request(RoomTypeServiceRig.Dept1).EditStamped(new EditRoomTypeCommand { Id = id, Code = "SUP", Name = "Tên khác", GuestNumber = 2, Order = 1, Status = false });
        stop.Status.Should().BeTrue(stop.Message);
        rig.ChannelStock.RoomTypes.Should().Equal(id, id, id);
    }

    [Fact]
    public async Task XepCaKhoangCuaLoaiDaGhep_ChiKhiChayThat()
    {
        using var rig = new ChannelSyncRig();
        var unmapped = rig.AddType("SUT", 1, mapped: false);
        var side = rig.Base.Side();
        var db = side.Reservation.Db;
        var hotel = side.Reservation.Hotel;
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var queue = new ChannelStockQueue(NullLogger<ChannelStockQueue>.Instance, new ChannelChangeRepository(db, cache, hotel), new ChannelConnectionRepository(db, cache, hotel),
            new ChannelRoomMapRepository(db, cache, hotel), new ChannelOrderRepository(db, cache, hotel), new HotelRepository(db, cache), hotel,
            new TimeSystemView(new TimeSystemRepository(db, cache, hotel), hotel));

        await queue.EnqueueRoomTypesAsync([rig.Type, unmapped]);

        rig.Queue("SourceEventCode = 'LOAI-PHONG'").Should().Be(1);
        rig.Queue($"RoomTypeId = {rig.Type} AND DateFrom = '{ChannelSyncRig.Night(0):yyyy-MM-dd}'").Should().Be(1);

        rig.Sql("UPDATE \"ChannelConnection\" SET Mode = 0");
        await queue.EnqueueRoomTypesAsync([rig.Type]);
        rig.Queue("SourceEventCode = 'LOAI-PHONG'").Should().Be(1);
    }

    // ── 19. Nhật ký lỗi lặp và khối bị cắt ──

    [Fact]
    public async Task ViecTuDongLoiGiongHet_MotDongMoiGio_ViecTayVaLoiKhacVanGhi()
    {
        using var rig = new ChannelSyncRig();
        var side = rig.Base.Side();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var writer = new ChannelSyncLogWriter(new ChannelSyncLogRepository(side.Reservation.Db, cache, side.Reservation.Hotel),
            new FakeCurrentUserService(ReservationRig.Dept1) { UserId = ReservationRig.ActorId }, NullLogger<ChannelSyncLogWriter>.Instance);
        ChannelSyncLogEntry Failure(string message, bool automatic = true, int items = 0)
            => new() { Operation = EChannelSyncOp.Receive, Result = EChannelSyncResult.Failed, Scope = "Nhận đơn", Message = message, Automatic = automatic, ItemCount = items };

        await writer.WriteAsync(Failure("chưa trả lời"));
        await writer.WriteAsync(Failure("chưa trả lời"));
        rig.Logs().Should().Be(1);
        await writer.WriteAsync(Failure("lỗi khác"));
        await writer.WriteAsync(Failure("chưa trả lời", automatic: false));
        await writer.WriteAsync(Failure("chưa trả lời", items: 2));
        rig.Logs().Should().Be(4);

        rig.Sql($"UPDATE \"ChannelSyncLog\" SET CreatedDate = '{ReservationRig.Text(DateTime.Now.AddHours(-2))}'");
        await writer.WriteAsync(Failure("chưa trả lời"));
        rig.Logs().Should().Be(5);

        await writer.WriteAsync(new ChannelSyncLogEntry
        {
            Operation = EChannelSyncOp.Push, Result = EChannelSyncResult.Success, Scope = "x", RequestPayload = new string('a', ChannelSyncLog.PayloadMaxLength + 5), ResponsePayload = "ngắn",
        });
        rig.Rows("SELECT length(RequestPayload) || '|' || substr(RequestPayload, -8) || '|' || ResponsePayload FROM \"ChannelSyncLog\" ORDER BY Id DESC LIMIT 1")
            .Single().Should().Be($"{ChannelSyncLog.PayloadMaxLength}|{ChannelSyncLogWriter.CutMark}|ngắn");
    }

    // ── Dòng Lỗi được thử lại, thẻ không đỏ mãi ──

    private static DateTime T0 => ChannelSyncClock.Now.AddSeconds(5);

    private static long CardOk(ChannelSyncRig rig) => rig.Count("SELECT COALESCE(LastPushOk, -1) FROM \"ChannelConnectionState\"");

    private static Task<ChannelAutoPushResult> Tick(ChannelSyncRig rig, int minutes)
    {
        rig.DueAgain();
        return rig.Side().Auto.RunAsync(T0.AddMinutes(minutes), null);
    }

    private static async Task<int> RefusedType(ChannelSyncRig rig)
    {
        var other = rig.AddType("SUP", 3);
        rig.Enqueue(other, 0, 0);
        rig.Link.RefusedOnSave.Add("SUP");
        await Tick(rig, 0);
        rig.Queue("Status = 3").Should().Be(1);
        return other;
    }

    private static async Task Reconcile(ChannelSyncRig rig)
    {
        var side = rig.Base.Side();
        var db = side.Reservation.Db;
        var hotel = side.Reservation.Hotel;
        using var cache = new MemoryCache(new MemoryCacheOptions());
        await new ChannelReconcileRunner(new ChannelChangeRepository(db, cache, hotel), new App.Modules.PMS.Persistence.RoomTypeRepository(db, cache, hotel),
            new TimeSystemView(new TimeSystemRepository(db, cache, hotel), hotel)).EnqueueAsync([], 365);
    }

    private static void TriedLongAgo(ChannelSyncRig rig)
        => rig.Sql($"UPDATE \"ChannelChange\" SET UpdatedDate = '{ReservationRig.Text(DateTime.Now.AddHours(-2))}' WHERE Status = 3");

    [Fact]
    public async Task SuaOHotelLinkRoiDayTay_TheHetDoONhipSau()
    {
        using var rig = new ChannelSyncRig();
        var other = await RefusedType(rig);
        CardOk(rig).Should().Be(0);
        rig.Link.RefusedOnSave.Clear();
        var held = rig.Side().Numbers.GetAsync(ChannelSyncRig.Day(0), ChannelSyncRig.Day(0)).GetAwaiter().GetResult()!.Numbers.Single(x => x.RoomTypeId == other).Value;

        (await rig.Side().Service.Push(ChannelSyncRig.Cells(other, (0, held)))).Data!.Pushed.Should().Be(1);
        await Tick(rig, 2);

        rig.Queue("Status = 3").Should().Be(0);
        CardOk(rig).Should().Be(1);
    }

    [Fact]
    public async Task DoiSoat_ChuaDuMotGioThiChuaGoiLai_TheVanDo_VanBiTuChoiThiLaiLoi()
    {
        using var rig = new ChannelSyncRig();
        await RefusedType(rig);
        var sent = rig.Link.Saves.Count;

        await Reconcile(rig);
        rig.Queue("Status = 0 AND Attempts > 0").Should().Be(1);
        await Tick(rig, 2);
        rig.Link.Saves.Should().HaveCount(sent);
        CardOk(rig).Should().Be(0);

        await Tick(rig, 61);
        rig.Link.Saves.Count.Should().BeGreaterThan(sent);
        rig.Queue("Status = 3").Should().Be(1);
        CardOk(rig).Should().Be(0);
    }

    [Fact]
    public async Task DoiSoat_DongLoiCuaLoaiDaBoGhep_DuocDong()
    {
        using var rig = new ChannelSyncRig();
        var other = await RefusedType(rig);
        rig.Sql($"DELETE FROM \"ChannelRoomMap\" WHERE RoomTypeId = {other}");
        TriedLongAgo(rig);

        await Reconcile(rig);
        await Tick(rig, 2);

        rig.Queue($"Status = 4 AND LastErrorCode = '{ChannelPushRules.CodeUnmapped}'").Should().Be(1);
        CardOk(rig).Should().Be(1);
    }
}
