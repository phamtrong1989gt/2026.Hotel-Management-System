using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using FluentAssertions;

namespace App.Tests.PMS.Modules.OperationsReport;

/// <summary>
/// Loại phòng Không lưu trú (A-186) đứng NGOÀI công suất của báo cáo vận hành (Báo cáo nhanh, Tổng quan, Kiểm soát nội bộ — A-238): thêm hội trường đang ở có tiền phòng, mọi số công suất Y NHƯ chưa thêm;
/// tiền của nó ra trường / dòng riêng; tổng doanh thu vẫn đủ. Đối chứng: cùng hội trường là loại lưu trú thì số ĐỔI.
/// </summary>
public sealed class OperationsReportNonLodgingTests
{
    private const decimal HallMoney = 2_000_000m;
    private static readonly DateTime Today = OperationsReportRig.Today;
    private static readonly DateTime Yesterday = OperationsReportRig.Yesterday;

    private static void SeedHall(OperationsReportRig rig, bool nonLodging)
    {
        var hall = rig.Base.SeedRoomType(1, "HT", "Hoi truong");
        Execute(rig, $"UPDATE \"RoomType\" SET IsNonLodging = {(nonLodging ? 1 : 0)} WHERE Id = {hall}");
        var room = rig.Base.SeedRoom(1, (int)rig.Base.Count("SELECT Id FROM \"Zone\" WHERE HotelId = 1"), (int)rig.Base.Count("SELECT Id FROM \"Floor\" WHERE HotelId = 1"), hall, "901", order: 9);
        var stay = rig.SeedStay(1, rig.R3, hall, 3, Yesterday.AddDays(-1).AddHours(8), Today.AddDays(2).AddHours(18), roomId: room);
        var tx = rig.SeedTx(1, rig.R3, rig.SvcRoom, HallMoney, Yesterday, "ROOM_DAY", folio: stay);
        Execute(rig, $"UPDATE \"Transaction\" SET UseReservationRoomId = {stay} WHERE Id = {tx}");
        Execute(rig, $"INSERT INTO \"NightAuditAvailability\" (NightAuditLogId, RoomTypeId, AvailableRooms) SELECT Id, {hall}, 1 FROM \"NightAuditLog\" WHERE HotelId = 1 AND Id IN (SELECT NightAuditLogId FROM \"NightAuditAvailability\")");
    }

    private static void Execute(OperationsReportRig rig, string sql)
    {
        using var command = rig.Base.Connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static async Task<OperationsReportDailyFlashDTO> Flash(OperationsReportRig rig, DateTime day)
        => (await rig.Request().Service.GetDailyFlash(new OperationsReportDayQuery { Date = day })).Data!;

    private static async Task<OperationsReportDashboardDTO> Dashboard(OperationsReportRig rig, DateTime day)
        => (await rig.Request().Service.GetDashboard(new OperationsReportDayQuery { Date = day }, revenueAllowed: true)).Data!;

    [Fact]
    public async Task BaoCaoNhanh_HoiTruongDungNgoaiCongSuat_TienRaDongRieng_TongVanDu()
    {
        using var plain = new OperationsReportRig();
        using var rig = new OperationsReportRig();
        SeedHall(rig, nonLodging: true);

        foreach (var day in new[] { Yesterday, Today })
        {
            var flash = await Flash(rig, day);
            var before = await Flash(plain, day);
            (flash.Available, flash.Sold, flash.OccupancyPercent, flash.RoomRevenue, flash.Adr, flash.Revpar, flash.RoomPart, flash.HourPart, flash.OtherPart)
                .Should().Be((before.Available, before.Sold, before.OccupancyPercent, before.RoomRevenue, before.Adr, before.Revpar, before.RoomPart, before.HourPart, before.OtherPart));
        }

        var yesterday = await Flash(rig, Yesterday);
        yesterday.NonLodgingRevenue.Should().Be(HallMoney);
        yesterday.TotalRevenue.Should().Be((await Flash(plain, Yesterday)).TotalRevenue + HallMoney);

        var lines = OperationsReportService.FlashLines(yesterday);
        var index = lines.FindIndex(x => x.Label == "Doanh thu phòng");
        lines[index + 1].Label.Should().Be("Doanh thu không lưu trú");
        lines[index + 1].Value.Should().Be("2.000.000");
        OperationsReportService.FlashLines(await Flash(plain, Yesterday)).Should().NotContain(x => x.Label == "Doanh thu không lưu trú");
    }

    [Fact]
    public async Task TongQuan_HoiTruongKhongVaoCongSuat_DemToi_VaPhongBiLoai()
    {
        using var plain = new OperationsReportRig();
        using var rig = new OperationsReportRig();
        SeedHall(rig, nonLodging: true);

        foreach (var day in new[] { Yesterday, Today })
        {
            var now = await Dashboard(rig, day);
            var before = await Dashboard(plain, day);
            (now.Available, now.Sold, now.OccupancyPercent, now.MonthOccupancyPercent, now.Adr, now.Revpar, now.MonthAdr, now.MonthRevpar, now.ExcludedRooms, now.TomorrowFree)
                .Should().Be((before.Available, before.Sold, before.OccupancyPercent, before.MonthOccupancyPercent, before.Adr, before.Revpar, before.MonthAdr, before.MonthRevpar, before.ExcludedRooms, before.TomorrowFree));
            now.Forward.Should().BeEquivalentTo(before.Forward);
            now.TomorrowRows.Should().BeEquivalentTo(before.TomorrowRows);
            now.Trend.Select(x => x.OccupancyPercent).Should().Equal(before.Trend.Select(x => x.OccupancyPercent));
        }

        (await Dashboard(rig, Yesterday)).Revenue!.Day.Should().Be((await Dashboard(plain, Yesterday)).Revenue!.Day + HallMoney);
    }

    [Fact]
    public async Task KiemSoatNoiBo_MauSoDoanhThuPhong_KhongGomHoiTruong()
    {
        using var plain = new OperationsReportRig();
        using var rig = new OperationsReportRig();
        SeedHall(rig, nonLodging: true);
        var query = new OperationsReportInternalControlQuery { FromDate = new DateTime(2026, 10, 1), ToDate = Today, ViewMode = 1, PageSize = 50, StockPageSize = 50 };

        var now = (await rig.Request().Service.GetInternalControl(query)).Data!;
        var before = (await plain.Request().Service.GetInternalControl(query)).Data!;

        now.Rows.Should().BeEquivalentTo(before.Rows);
    }

    [Fact]
    public async Task DoiChung_HoiTruongLaLoaiLuuTru_ThiSoDoi()
    {
        using var plain = new OperationsReportRig();
        using var rig = new OperationsReportRig();
        SeedHall(rig, nonLodging: false);

        var flash = await Flash(rig, Yesterday);
        var before = await Flash(plain, Yesterday);
        flash.Sold.Should().Be(before.Sold + 1);
        flash.Available.Should().Be(before.Available + 1);
        flash.RoomPart.Should().Be(before.RoomPart + HallMoney);
        flash.NonLodgingRevenue.Should().Be(0m);
        (await Dashboard(rig, Today)).Forward.Sum(x => x.TotalRooms).Should().Be((await Dashboard(plain, Today)).Forward.Sum(x => x.TotalRooms) + 14);
    }
}
