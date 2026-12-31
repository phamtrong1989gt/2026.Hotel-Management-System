using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelLink;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.EInvoiceProvider;
using App.Tests.PMS.Modules.Reservation;
using FluentAssertions;

namespace App.Tests.PMS.Modules.ChannelSync;

/// <summary>Đẩy tự động (F-16-04): chỉ gửi ô khác, gộp ngày, dừng đúng lúc, thử lại, chưa nhận được đơn.</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class ChannelPushRunnerTests
{
    private static DateTime T0 => _t0.Value;

    private static readonly Lazy<DateTime> _t0 = new(() => ChannelSyncClock.Now.AddSeconds(5));

    private static Task<ChannelAutoPushResult> Run(ChannelSyncRig rig, DateTime? now = null, DateTime? failingSince = null)
        => rig.Side().Auto.RunAsync(now ?? T0, failingSince);

    [Fact]
    public async Task ChiGuiOKhac_GopNgayLienNhauCungSo_NgayThieuVanGui()
    {
        using var rig = new ChannelSyncRig();
        rig.Enqueue(rig.Type, 0, 5);
        rig.Hold("DLX", 2, 2);      // đêm +2 đã khớp
        rig.Hold("DLX", 7, 4);      // đêm +4 lệch
        // các đêm khác Hotel Link không trả ⇒ chưa biết, gửi

        var result = await Run(rig);

        result.Cells.Should().Be(5);
        ChannelSyncRig.Lines(rig.Link.Saves.Single()).Should().Equal(("DLX", 0, 1, 2), ("DLX", 3, 5, 2));
        rig.Queue($"Status = {(int)EChannelChangeStatus.Done}").Should().Be(1);
        rig.Logs($"Operation = 1 AND Result = 1 AND ItemCount = 5 AND CreatedUser = 0").Should().Be(1);
        rig.Count("SELECT COUNT(*) FROM \"ChannelConnectionState\" WHERE LastPushOk = 1 AND LastPushCells = 5 AND PushLeaseUntil IS NULL").Should().Be(1);
    }

    [Fact]
    public async Task SoHetPhong_DayKhong_VaKhongCoGiKhacThiKhongGuiKhongGhiNhatKy()
    {
        using var rig = new ChannelSyncRig();
        rig.Enqueue(rig.Type, 0, 1);
        rig.Hold("DLX", 2, 0, 1);

        await Run(rig);

        rig.Link.Saves.Should().BeEmpty();
        rig.Logs().Should().Be(0);
        rig.Queue($"Status = {(int)EChannelChangeStatus.Done}").Should().Be(1);
    }

    [Fact]
    public async Task ChiaDoanMuoiNgay_DoanGanTruoc_CatTheoSoNgayDayTruoc_DemDaQuaThiBoQua()
    {
        using var rig = new ChannelSyncRig();
        rig.Sql("UPDATE \"ChannelConnection\" SET PushDays = 25");
        rig.Enqueue(rig.Type, -5, 400);
        rig.Enqueue(rig.Type, -9, -1);
        rig.Enqueue(rig.Type, 30, 40);

        await Run(rig);

        rig.Link.Gets.Select(x => (x.From, x.To)).Should().Equal(
            (ChannelSyncRig.Night(0), ChannelSyncRig.Night(9)), (ChannelSyncRig.Night(10), ChannelSyncRig.Night(19)), (ChannelSyncRig.Night(20), ChannelSyncRig.Night(24)));
        rig.Link.Inventory.Keys.Max(x => x.Night).Should().Be(ChannelSyncRig.Night(24));
        rig.Queue("LastErrorCode = 'QUA_NGAY' AND Status = 4").Should().Be(1);
        rig.Queue("LastErrorCode = 'NGOAI_PHAM_VI' AND Status = 4").Should().Be(1);
    }

    [Fact]
    public async Task LoaiChuaGhepThiBoQua_ChayThuThiBoQuaKhongGoi()
    {
        using var rig = new ChannelSyncRig();
        var free = rig.AddType("NEW", 1, mapped: false);
        rig.Enqueue(free, 0, 1);
        await Run(rig);
        rig.Queue("LastErrorCode = 'CHUA_GHEP' AND Status = 4").Should().Be(1);
        rig.Link.Gets.Should().BeEmpty();

        rig.Sql("UPDATE \"ChannelConnection\" SET Mode = 0");
        rig.Enqueue(rig.Type, 0, 1);
        rig.DueAgain();
        await Run(rig);

        rig.Queue("LastErrorCode = 'CHAY_THU' AND Status = 4").Should().Be(1);
        rig.Link.Gets.Should().BeEmpty();
        rig.Link.Saves.Should().BeEmpty();
    }

    [Theory]
    [InlineData("UPDATE \"ChannelConnection\" SET PushEnabled = 0")]
    [InlineData("UPDATE \"Hotel\" SET ChannelSyncEnabled = 0")]
    [InlineData("UPDATE \"ChannelConnectionState\" SET LastAuthOk = 0")]
    public async Task TienDieuKienKhongDu_KhongGoiKhongDongVaoHangDoi(string sql)
    {
        using var rig = new ChannelSyncRig();
        rig.Enqueue(rig.Type, 0, 1);
        rig.Sql(sql);

        await Run(rig);

        rig.Link.Gets.Should().BeEmpty();
        rig.Queue("Status = 0").Should().Be(1);
    }

    [Fact]
    public async Task ChuaToiHanDayMoiNPhutThiKhongChay()
    {
        using var rig = new ChannelSyncRig();
        rig.Enqueue(rig.Type, 0, 0);
        await Run(rig);
        rig.Enqueue(rig.Type, 1, 1);

        (await Run(rig, T0.AddMinutes(2))).Ran.Should().BeFalse();
        rig.Queue("Status = 0").Should().Be(1);
        (await Run(rig, T0.AddMinutes(6))).Ran.Should().BeTrue();
        rig.Queue("Status = 0").Should().Be(0);
    }

    [Theory]
    [InlineData("UPDATE \"Hotel\" SET ChannelSyncEnabled = 0")]
    [InlineData("UPDATE \"ChannelConnection\" SET Mode = 0")]
    [InlineData("UPDATE \"ChannelConnection\" SET PushEnabled = 0")]
    [InlineData("UPDATE \"ChannelConnection\" SET PropertyCode = 'P2'")]
    public async Task CongTacHayCauHinhDoiGiuaLuot_DungODoanKe(string sql)
    {
        using var rig = new ChannelSyncRig();
        rig.Enqueue(rig.Type, 0, 24);
        rig.Link.OnSave = () =>
        {
            rig.Sql(sql);
            return Task.CompletedTask;
        };

        await Run(rig);

        rig.Link.Saves.Should().ContainSingle("đoạn sau không được gửi");
        rig.Queue($"Status = 0 AND Attempts = 0 AND DateFrom = '{ChannelSyncRig.Night(10):yyyy-MM-dd}'").Should().Be(1, "phần đã xong bỏ khỏi dòng, phần còn lại chờ");
    }

    [Fact]
    public async Task DoiKhoaTrongLucDocHotelLink_KhongGui()
    {
        using var rig = new ChannelSyncRig();
        rig.Enqueue(rig.Type, 0, 1);
        rig.Link.OnGet = () =>
        {
            rig.Sql("UPDATE \"ChannelConnection\" SET PropertyCode = 'P2'");
            return Task.CompletedTask;
        };

        await Run(rig);

        rig.Link.Saves.Should().BeEmpty();
        rig.Queue("Status = 0").Should().Be(1);
    }

    [Fact]
    public async Task HaiLuotCungLuc_ChiMotLuotGui()
    {
        using var rig = new ChannelSyncRig();
        rig.Enqueue(rig.Type, 0, 1);
        ChannelAutoPushResult? second = null;
        rig.Link.OnSave = async () =>
        {
            rig.DueAgain();
            second = await Run(rig, T0.AddMinutes(10));
        };

        await Run(rig);

        second!.Ran.Should().BeFalse();
        rig.Link.Saves.Should().ContainSingle();
        rig.Link.Gets.Should().ContainSingle();
    }

    [Fact]
    public async Task MatHanThueTrongLucDoc_KhongGui()
    {
        using var rig = new ChannelSyncRig();
        rig.Enqueue(rig.Type, 0, 1);
        rig.Link.OnGet = () =>
        {
            rig.Sql("UPDATE \"ChannelConnectionState\" SET PushLeaseUntil = '2030-01-01 00:00:00'");
            return Task.CompletedTask;
        };

        await Run(rig);

        rig.Link.Saves.Should().BeEmpty();
    }

    [Fact]
    public async Task MatHanThue_DungKhongGuiTiep()
    {
        using var rig = new ChannelSyncRig();
        rig.Enqueue(rig.Type, 0, 24);
        rig.Link.OnSave = () =>
        {
            rig.Sql("UPDATE \"ChannelConnectionState\" SET PushLeaseUntil = '2030-01-01 00:00:00'");
            return Task.CompletedTask;
        };

        await Run(rig);

        rig.Link.Saves.Should().ContainSingle();
        rig.Count("SELECT COUNT(*) FROM \"ChannelConnectionState\" WHERE PushLeaseUntil = '2030-01-01 00:00:00'").Should().Be(1, "không nhả hạn thuê của lượt khác");
    }

    [Fact]
    public async Task QuaTamPhut_PhanConLaiDeNhipSau_KhongTinhLanThu()
    {
        using var rig = new ChannelSyncRig();
        rig.Enqueue(rig.Type, 0, 24);
        rig.Link.OnSave = () =>
        {
            rig.Clock.Now = rig.Clock.Now.AddMinutes(9);
            return Task.CompletedTask;
        };

        await Run(rig);

        rig.Link.Saves.Should().ContainSingle();
        rig.Queue($"Status = 0 AND Attempts = 0 AND DateFrom = '{ChannelSyncRig.Night(10):yyyy-MM-dd}'").Should().Be(1);
    }

    [Fact]
    public async Task MotLoaiBiTuChoi_LoaiKhacVanXong()
    {
        using var rig = new ChannelSyncRig();
        var other = rig.AddType("SUP", 3);
        rig.Enqueue(rig.Type, 0, 1);
        rig.Enqueue(other, 0, 1);
        rig.Link.RefusedOnSave.Add("SUP");

        var result = await Run(rig);

        result.Cells.Should().Be(2);
        result.Ok.Should().BeFalse();
        rig.Link.Inventory.Keys.Select(x => x.Room).Distinct().Should().Equal("DLX");
        rig.Queue($"RoomTypeId = {rig.Type} AND Status = 2").Should().Be(1);
        rig.Queue($"RoomTypeId = {other} AND Status = 3 AND LastErrorCode = 'VINH_VIEN' AND LastErrorMessage LIKE 'Invalid room%'").Should().Be(1);
        rig.Logs("Result = 2 AND ErrorCode = 'VINH_VIEN' AND ItemCount = 2").Should().Be(1);
    }

    [Fact]
    public async Task MaLoaiSaiKhiDoc_LoaiKhacVanDuocDay()
    {
        using var rig = new ChannelSyncRig();
        var other = rig.AddType("SUP", 3);
        rig.Enqueue(rig.Type, 0, 0);
        rig.Enqueue(other, 0, 0);
        rig.Link.RefusedOnGet.Add("SUP");

        await Run(rig);

        ChannelSyncRig.Lines(rig.Link.Saves.Single()).Should().Equal(("DLX", 0, 0, 2));
        rig.Queue($"RoomTypeId = {other} AND Status = 3").Should().Be(1);
    }

    [Fact]
    public async Task LoiTam_ThangThuLai_GiuBaMuoiPhut_KhongBaoGioThanhLoiHan()
    {
        using var rig = new ChannelSyncRig();
        rig.Enqueue(rig.Type, 0, 0);
        rig.Link.GetError = HotelLinkErrorKind.TamThoi;
        var now = T0;
        var waits = new List<double>();

        for (var attempt = 1; attempt <= 8; attempt++)
        {
            rig.DueAgain();
            await Run(rig, now);
            var row = rig.Side().Db.Set<App.Modules.PMS.Domain.ChannelChange>().Single();
            (row.Status, row.Attempts).Should().Be((EChannelChangeStatus.Pending, attempt));
            waits.Add((row.NextAttemptAt - now).TotalMinutes);
            rig.DueAgain();
            var before = rig.Link.Gets.Count;
            await Run(rig, row.NextAttemptAt.AddSeconds(-1));
            rig.Link.Gets.Count.Should().Be(before, "chưa tới lần thử kế");
            now = row.NextAttemptAt.AddSeconds(1);
        }

        waits.Should().Equal(1, 2, 5, 10, 30, 30, 30, 30);
        rig.Queue("Status = 3").Should().Be(0);
        rig.Logs("ErrorCode = 'TAM_THOI'").Should().Be(1, "lỗi giống hệt trong một giờ chỉ một dòng");
    }

    [Fact]
    public async Task KhoaBiTuChoi_DanhDauKetNoiHong()
    {
        using var rig = new ChannelSyncRig();
        rig.Enqueue(rig.Type, 0, 0);
        rig.Link.GetError = HotelLinkErrorKind.XacThuc;

        await Run(rig);

        rig.Count("SELECT COUNT(*) FROM \"ChannelConnectionState\" WHERE LastAuthOk = 0").Should().Be(1);
        rig.Queue("Status = 0 AND Attempts = 0").Should().Be(1);
        rig.Link.Saves.Should().BeEmpty();
    }

    [Fact]
    public async Task KeoDonLoi_Hoan_QuaBaMuoiPhutThiChiDayOGiam()
    {
        using var rig = new ChannelSyncRig();
        rig.Base.Link.FetchError = HotelLinkErrorKind.TamThoi;
        rig.Enqueue(rig.Type, 0, 3);
        rig.Hold("DLX", 5, 0);      // giảm (5 → 2)
        rig.Hold("DLX", 0, 1);      // tăng
        rig.Hold("DLX", 2, 2);      // khớp; đêm +3 chưa biết

        var held = await Run(rig);

        (held.Ran, held.PullFailing).Should().Be((false, true));
        rig.Link.Gets.Should().BeEmpty();
        rig.Queue("Status = 0").Should().Be(1);
        rig.Count($"SELECT COUNT(*) FROM \"ChannelConnectionState\" WHERE LastPushOk = 0 AND LastPushMessage = '{ChannelPushRules.MsgNoPull}'").Should().Be(1);

        rig.DueAgain();
        await Run(rig, T0.AddMinutes(20), failingSince: T0);
        rig.Link.Saves.Should().BeEmpty("chưa quá 30 phút");

        rig.DueAgain();
        var forced = await Run(rig, T0.AddMinutes(31), failingSince: T0);

        forced.PullFailing.Should().BeTrue();
        ChannelSyncRig.Lines(rig.Link.Saves.Single()).Should().Equal(("DLX", 0, 0, 2));
        rig.Queue($"Status = 0 AND DateFrom = '{ChannelSyncRig.Night(1):yyyy-MM-dd}'").Should().Be(1, "ô chưa đẩy được vẫn chờ");
    }

    [Fact]
    public async Task TatTuKeoDon_VanKeoNgayTruocKhiGui()
    {
        using var rig = new ChannelSyncRig();
        rig.Sql("UPDATE \"ChannelConnection\" SET PullEnabled = 0");
        rig.Enqueue(rig.Type, 0, 0);

        await Run(rig);

        rig.Base.Link.Fetches.Should().Be(1);
        rig.Link.Saves.Should().ContainSingle();
    }

    [Fact]
    public async Task LuotNaoCoViecCungKeoLai_KhongCoViecThiKhongKeo()
    {
        using var rig = new ChannelSyncRig();
        rig.Enqueue(rig.Type, 0, 0);
        await Run(rig);
        rig.DueAgain();
        await Run(rig, ChannelSyncClock.Now.AddMinutes(1));
        rig.Base.Link.Fetches.Should().Be(1, "không có dòng tới hạn");

        rig.Enqueue(rig.Type, 0, 0);
        rig.DueAgain();
        await Run(rig, ChannelSyncClock.Now.AddMinutes(1));
        rig.Base.Link.Fetches.Should().Be(2, "vừa kéo một phút trước vẫn kéo lại");
    }

    [Fact]
    public async Task SoTinhTaiLucGui_DatPhongVaoGiuaLucDoc()
    {
        using var rig = new ChannelSyncRig();
        rig.Enqueue(rig.Type, 0, 0);
        rig.Link.OnGet = () =>
        {
            rig.Base.Rig.SeedBooking("BK-MOI");
            return Task.CompletedTask;
        };

        await Run(rig);

        rig.Link.Saves.Single().Single().Quantity.Should().Be(1);
    }

    [Fact]
    public async Task DonDep_HangDoiBaMuoiNgay_NhatKyChinMuoiNgay()
    {
        using var rig = new ChannelSyncRig();
        for (var i = 0; i < 4; i++)
            rig.Enqueue(rig.Type, 0, 0);
        rig.Sql("UPDATE \"ChannelChange\" SET Status = 2, ProcessedDate = '2026-01-01 00:00:00' WHERE Id = 1");
        rig.Sql($"UPDATE \"ChannelChange\" SET Status = 4, ProcessedDate = '{ReservationRig.Text(T0.AddDays(-29))}' WHERE Id = 2");
        rig.Sql("UPDATE \"ChannelChange\" SET Status = 3, ProcessedDate = '2026-01-01 00:00:00' WHERE Id = 3");
        foreach (var (hotel, age) in new[] { (1, 91), (1, 89), (2, 200) })
            rig.Base.Rig.Base.SeedRaw("ChannelSyncLog", ("HotelId", hotel), ("Operation", 2), ("Result", 1), ("Scope", "x"), ("ItemCount", 0), ("DurationMs", 0),
                ("CreatedDate", ReservationRig.Text(T0.AddDays(-age))), ("CreatedUser", 0));

        (await rig.Side().Cleaner.CleanAsync(T0)).Should().Be(2);

        rig.Rows("SELECT Id FROM \"ChannelChange\" ORDER BY Id").Should().Equal("2", "3", "4");
        rig.Logs("HotelId = 1").Should().Be(1);
        rig.Logs("HotelId = 2").Should().Be(1, "khách sạn khác dọn ở lượt của nó");
    }
}
