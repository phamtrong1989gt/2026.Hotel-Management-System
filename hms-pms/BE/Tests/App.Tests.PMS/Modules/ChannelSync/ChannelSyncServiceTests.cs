using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelLink;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.EInvoiceProvider;
using App.Tests.PMS.Modules.Reservation;
using FluentAssertions;

namespace App.Tests.PMS.Modules.ChannelSync;

/// <summary>Màn «Đồng bộ phòng trống» (F-16-05) và hộp «Nhật ký Hotel Link» (F-16-08) qua dịch vụ thật.</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class ChannelSyncServiceTests
{
    private static ChannelSyncRangeCommand Range(int days = 3, int offset = 0, params int[] types)
        => new() { From = ChannelSyncRig.Day(offset), Days = days, RoomTypeIds = [.. types] };

    [Fact]
    public async Task Board_SoPmsVaDaiSo_KhongGoiHotelLink()
    {
        using var rig = new ChannelSyncRig();
        rig.AddType("NEW", 1, mapped: false);
        rig.Base.Rig.SeedBooking("BK-1");

        var board = (await rig.Side().Service.Board(Range())).Data!;

        board.NotReady.Should().BeNull();
        board.Rooms.Should().ContainSingle();
        board.Rooms[0].Cells.Select(x => x.Base).Should().Equal(1, 1, 2);
        board.Unmapped.Should().ContainSingle();
        rig.Link.Gets.Should().BeEmpty();
    }

    [Theory]
    [InlineData("UPDATE \"Hotel\" SET ChannelSyncEnabled = 0", ChannelSyncService.NotReadyOff)]
    [InlineData("DELETE FROM \"ChannelRoomMap\"", ChannelSyncService.NotReadyNoMap)]
    public async Task Board_ChuaSanSang(string sql, string expected)
    {
        using var rig = new ChannelSyncRig();
        rig.Sql(sql);

        (await rig.Side().Service.Board(Range())).Data!.NotReady.Should().Be(expected);
    }

    [Theory]
    [InlineData(0, 32, ChannelSyncService.MsgDays)]
    [InlineData(-1, 3, ChannelSyncService.MsgPastDate)]
    public async Task KhoangNgaySai(int offset, int days, string message)
    {
        using var rig = new ChannelSyncRig();

        var board = await rig.Side().Service.Board(Range(days, offset));
        var read = await rig.Side().Service.ReadChannel(Range(days, offset));

        (board.Status, board.Message, read.Status, read.Message).Should().Be((false, message, false, message));
        rig.Link.Gets.Should().BeEmpty();
    }

    [Fact]
    public async Task ReadChannel_NgayThieuLaChuaBiet_DocTheoDoan_DoanSauHongVanTraPhanDaDoc()
    {
        using var rig = new ChannelSyncRig();
        rig.Hold("DLX", 0, 0);
        rig.Link.GetErrorFrom = 2;
        rig.Link.GetError = HotelLinkErrorKind.TamThoi;

        var read = await rig.Side().Service.ReadChannel(Range(25));

        read.Status.Should().BeTrue();
        read.Data!.Warning.Should().Be(ChannelPushRules.MsgNoAnswer);
        read.Data.Cells.Should().HaveCount(10);
        read.Data.Cells.Select(x => x.Channel).Take(2).Should().Equal(0, (int?)null);
        rig.Logs().Should().Be(0);
    }

    [Fact]
    public async Task ReadChannel_DocDu_KhongCoCauCanhBao()
    {
        using var rig = new ChannelSyncRig();
        rig.Hold("DLX", 0, 0);

        var read = await rig.Side().Service.ReadChannel(Range());

        // Lõi tự điền câu thành công vào Message; màn phải phân biệt được nhờ Warning trống.
        read.Status.Should().BeTrue();
        read.Message.Should().NotBeNullOrEmpty();
        read.Data!.Warning.Should().BeNull();
    }

    [Fact]
    public async Task ReadChannel_DoanDauHong_BaoLoi_KhoaBiTuChoiThiDanhDau()
    {
        using var rig = new ChannelSyncRig();
        rig.Link.GetError = HotelLinkErrorKind.XacThuc;

        var read = await rig.Side().Service.ReadChannel(Range());

        read.Status.Should().BeFalse();
        rig.Count("SELECT COUNT(*) FROM \"ChannelConnectionState\" WHERE LastAuthOk = 0").Should().Be(1);
    }

    [Fact]
    public async Task ReadChannel_CauHinhDoiTrongLucDoc_KhongTraSo_KhongDanhDauKhoa()
    {
        using var rig = new ChannelSyncRig();
        rig.Link.GetError = HotelLinkErrorKind.XacThuc;
        rig.Link.OnGet = () =>
        {
            rig.Sql("UPDATE \"ChannelConnection\" SET PropertyCode = 'P2'");
            return Task.CompletedTask;
        };

        var read = await rig.Side().Service.ReadChannel(Range());

        (read.Status, read.Message).Should().Be((false, ChannelPushRules.MsgChanged));
        rig.Count("SELECT COUNT(*) FROM \"ChannelConnectionState\" WHERE LastAuthOk = 0").Should().Be(0);
    }

    [Fact]
    public async Task DayTay_KetQuaTungO_SoSuaTayDuocDuaVeSoPms()
    {
        using var rig = new ChannelSyncRig();
        rig.Hold("DLX", 2, 0);
        rig.Hold("DLX", 5, 1);

        var result = await rig.Side().Service.Push(ChannelSyncRig.Cells(rig.Type, (0, 2), (1, 1), (2, 2)));

        result.Status.Should().BeTrue(result.Message);
        (result.Data!.Test, result.Data.Matched, result.Data.Pushed, result.Data.Rejected, result.Data.NotSent).Should().Be((false, 1, 2, 0, 0));
        result.Data.Cells.OrderBy(x => x.Date).Select(x => (x.State, x.Channel)).Should().Equal(("matched", 2), ("pushed", 1), ("pushed", 2));
        rig.Logs($"Operation = 1 AND CreatedUser = {ReservationRig.ActorId} AND ItemCount = 2").Should().Be(1);
        rig.Queue($"SourceEventCode = '{ChannelPushRules.SourceManual}' AND DateFrom = '{ChannelSyncRig.Night(1):yyyy-MM-dd}' AND DateTo = '{ChannelSyncRig.Night(1):yyyy-MM-dd}'").Should().Be(1);
        rig.Queue().Should().Be(1, "ô đúng bằng số PMS không xếp lại");
        rig.Count("SELECT COUNT(*) FROM \"ChannelConnectionState\" WHERE PushLeaseUntil IS NULL AND LastPushAt IS NULL").Should().Be(1, "đẩy tay không ghi mốc đẩy tự động");

        await rig.Side().Auto.RunAsync(ChannelSyncClock.Now.AddSeconds(5), null);

        rig.Link.Inventory[("DLX", ChannelSyncRig.Night(1))].Should().Be(2);
        var board = (await rig.Side().Service.Board(Range())).Data!;
        (board.Status.Manual!.User, board.Status.Manual.Cells).Should().Be(("Lan", 2));
    }

    [Fact]
    public async Task DayTay_ChayThu_KhongGui()
    {
        using var rig = new ChannelSyncRig();
        rig.Sql("UPDATE \"ChannelConnection\" SET Mode = 0");

        var result = await rig.Side().Service.Push(ChannelSyncRig.Cells(rig.Type, (0, 1)));

        result.Data!.Test.Should().BeTrue();
        (result.Data.Tested, result.Data.NotSent, result.Data.Cells.Single().State).Should().Be((1, 0, "tested"));
        rig.Link.Saves.Should().BeEmpty();
        rig.Queue().Should().Be(0);
        rig.Logs("Result = 3").Should().Be(1);
    }

    [Fact]
    public async Task DayTay_LoaiBiTuChoiKemCau_DutGiuaChungThiBaoChuaGui()
    {
        using var rig = new ChannelSyncRig();
        var other = rig.AddType("SUP", 3);
        rig.Link.RefusedOnSave.Add("SUP");
        var command = ChannelSyncRig.Cells(rig.Type, (0, 1));
        command.Cells!.AddRange(ChannelSyncRig.Cells(other, (0, 1)).Cells!);

        var result = await rig.Side().Service.Push(command);

        result.Data!.Cells.Single(x => x.RoomTypeId == other).State.Should().Be("rejected");
        result.Data.Cells.Single(x => x.RoomTypeId == other).Message.Should().StartWith("Invalid room");
        result.Data.Cells.Single(x => x.RoomTypeId == rig.Type).State.Should().Be("pushed");
        result.Data.Warning.Should().Be(ChannelPushRules.MsgRejected);

        rig.Link.RefusedOnSave.Clear();
        rig.Link.SaveError = HotelLinkErrorKind.TamThoi;
        var failed = await rig.Side().Service.Push(ChannelSyncRig.Cells(rig.Type, (0, 0)));
        (failed.Status, failed.Message).Should().Be((false, ChannelPushRules.MsgNoAnswer));
    }

    [Theory]
    [InlineData(0, -1, ChannelSyncService.MsgQuantity)]
    [InlineData(0, 3, ChannelSyncService.MsgQuantity)]
    [InlineData(-1, 1, ChannelSyncService.MsgPastDate)]
    public async Task DayTay_OSai(int offset, int quantity, string message)
    {
        using var rig = new ChannelSyncRig();

        var result = await rig.Side().Service.Push(ChannelSyncRig.Cells(rig.Type, (offset, quantity)));

        (result.Status, result.Message).Should().Be((false, message));
        rig.Link.Gets.Should().BeEmpty();
    }

    [Fact]
    public async Task DayTay_TrungO_RongO_LoaiChuaGhep_LoaiNgung()
    {
        using var rig = new ChannelSyncRig();
        var unmapped = rig.AddType("NEW", 1, mapped: false);
        var stopped = rig.AddType("OLD", 2, active: false);
        var service = rig.Side().Service;

        (await service.Push(new ChannelSyncPushCommand())).Message.Should().Be(ChannelSyncService.MsgNoCells);
        (await service.Push(ChannelSyncRig.Cells(rig.Type, (0, 1), (0, 2)))).Message.Should().Be(ChannelSyncService.MsgDuplicateCell);
        (await service.Push(ChannelSyncRig.Cells(unmapped, (0, 1)))).Message.Should().Be(ChannelSyncService.MsgNotMapped);
        (await service.Push(ChannelSyncRig.Cells(stopped, (0, 1)))).Message.Should().Be(ChannelSyncService.MsgInactive);
        (await service.Push(ChannelSyncRig.Cells(stopped, (0, 0)))).Status.Should().BeTrue();
    }

    [Fact]
    public async Task DayTay_DangCoLuotKhac_ChoHaiMuoiGiayRoiBao()
    {
        using var rig = new ChannelSyncRig();
        rig.Sql("UPDATE \"ChannelConnectionState\" SET PushLeaseUntil = '2030-01-01 00:00:00'");

        var result = await rig.Side().Service.Push(ChannelSyncRig.Cells(rig.Type, (0, 1)));

        (result.Status, result.Message).Should().Be((false, ChannelPushRules.MsgBusy));
        rig.Clock.Waits.Sum(x => x.TotalSeconds).Should().Be(20);
        rig.Link.Gets.Should().BeEmpty();
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(true, "Khách")]
    public async Task Holds_TenKhachChiChoNguoiCoQuyenXemDatPhong_LyDoKhoaLuonHien(bool permitted, string? guest)
    {
        using var rig = new ChannelSyncRig();
        if (permitted)
            rig.Base.Rig.Base.Users.Actions.Add("Reservation/Index");
        rig.Base.Rig.SeedBooking("BK-1");
        rig.Block(rig.Base.Rig.Room102, 0, 1);

        var holds = (await rig.Side().Service.Holds(new ChannelSyncHoldsCommand { RoomTypeId = rig.Type, Date = ChannelSyncRig.Day(0) })).Data!;

        holds.Rows.Single(x => x.Status != 99).Guest.Should().Be(guest);
        holds.Rows.Single(x => x.Status == 99).Guest.Should().Be("Sửa điều hoà");
        (holds.Total - holds.Free, holds.Rows.Count).Should().Be((2, 2));
    }

    [Fact]
    public async Task NhatKy_LocPhanTrangMoiNhatTruoc_DanhSachKhongDocDuLieuGuiNhan()
    {
        using var rig = new ChannelSyncRig();
        foreach (var (hotel, day, op, user, result, scope) in new[]
                 {
                     (1, 1, 1, 0, 1, "DLX 01/11"), (1, 2, 2, ReservationRig.ActorId, 2, "đơn"), (1, 3, 1, ReservationRig.ActorId, 3, "SUP 03/11"), (2, 4, 1, 0, 1, "khác sạn"),
                 })
            rig.Base.Rig.Base.SeedRaw("ChannelSyncLog", ("HotelId", hotel), ("Operation", op), ("Result", result), ("Scope", scope), ("ItemCount", 1), ("DurationMs", 0),
                ("Message", "câu " + day), ("RequestPayload", "GUI"), ("ResponsePayload", "NHAN"), ("CreatedDate", $"2026-11-0{day} 10:00:00"), ("CreatedUser", user));
        var spy = new CapturedSql();
        var service = rig.Side(spy: spy).Service;

        var all = await service.SearchLogs(new ChannelSyncLogSearchPagedCommand { PageIndex = 1, PageSize = 2 });

        all.Total.Should().Be(3);
        all.Data!.Select(x => x.Range).Should().Equal("SUP 03/11", "đơn");
        all.Data![0].User.Should().Be("Lan");
        spy.Texts.Should().NotBeEmpty();
        spy.Texts.Should().NotContain(x => x.Contains("RequestPayload") || x.Contains("ResponsePayload"));

        async Task<List<string>> Find(ChannelSyncLogSearchPagedCommand command)
            => (await service.SearchLogs(command)).Data!.Select(x => x.Range).ToList();

        (await Find(new() { Op = EChannelSyncOp.Push })).Should().Equal("SUP 03/11", "DLX 01/11");
        (await Find(new() { User = 0 })).Should().Equal("DLX 01/11");
        (await Find(new() { Result = EChannelSyncResult.Failed })).Should().Equal("đơn");
        (await Find(new() { Range = "SUP" })).Should().Equal("SUP 03/11");
        (await Find(new() { Message = "câu 2" })).Should().Equal("đơn");
        (await Find(new() { AtFrom = new DateTime(2026, 11, 2), AtTo = new DateTime(2026, 11, 2) })).Should().Equal("đơn");
        (await service.LogUsers()).Data!.Select(x => x.Id).Should().Equal(0, ReservationRig.ActorId);

        var detail = (await service.GetLog(all.Data![0].Id)).Data!;
        (detail.RequestPayload, detail.ResponsePayload).Should().Be(("GUI", "NHAN"));
    }

    [Fact]
    public async Task CachLyKhachSan()
    {
        using var rig = new ChannelSyncRig();
        rig.Base.Rig.Base.SeedRaw("ChannelSyncLog", ("HotelId", 1), ("Operation", 1), ("Result", 1), ("Scope", "x"), ("ItemCount", 1), ("DurationMs", 0),
            ("CreatedDate", "2026-11-01 10:00:00"), ("CreatedUser", 0));
        var other = rig.Side(ReservationRig.Dept2).Service;

        (await other.SearchLogs(new ChannelSyncLogSearchPagedCommand())).Data.Should().BeEmpty();
        (await other.GetLog(1)).Status.Should().BeFalse();
        (await other.Board(Range())).Data!.Rooms.Should().BeEmpty();
        (await other.Push(ChannelSyncRig.Cells(rig.Type, (0, 1)))).Status.Should().BeFalse();
        (await other.Holds(new ChannelSyncHoldsCommand { RoomTypeId = rig.Type, Date = ChannelSyncRig.Day(0) })).Status.Should().BeFalse();
        rig.Link.Gets.Should().BeEmpty();
    }
}
