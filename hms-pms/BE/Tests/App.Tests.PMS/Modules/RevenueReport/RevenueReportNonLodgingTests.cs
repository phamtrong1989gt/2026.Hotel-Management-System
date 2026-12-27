using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using FluentAssertions;

namespace App.Tests.PMS.Modules.RevenueReport;

/// <summary>
/// Loại phòng Không lưu trú (A-186) đứng NGOÀI công suất của báo cáo doanh thu (A-238): thêm một hội trường đang ở, có tiền phòng, vào bộ dữ liệu — mọi số công suất phải Y NHƯ chưa thêm,
/// tiền của nó ra trường <c>NonLodgingRevenue</c>, tổng doanh thu vẫn đủ. Đối chứng: cùng hội trường nhưng là loại lưu trú thì số công suất ĐỔI.
/// </summary>
public sealed class RevenueReportNonLodgingTests
{
    private const decimal HallMoney = 2_000_000m;
    private static readonly DateTime From = RevenueReportRig.From;
    private static readonly DateTime Today = RevenueReportRig.Today;

    /// <summary>Thêm loại «Hội trường» (1 phòng), một phòng-đơn đang ở 19→22 và tiền phòng ngày 20 + ngày hệ thống.</summary>
    private static void SeedHall(RevenueReportRig rig, bool nonLodging)
    {
        var hall = rig.Base.SeedRoomType(1, "HT", "Hoi truong");
        Execute(rig, $"UPDATE \"RoomType\" SET IsNonLodging = {(nonLodging ? 1 : 0)} WHERE Id = {hall}");
        rig.Base.SeedRoom(1, (int)rig.Base.Count("SELECT Id FROM \"Zone\" WHERE HotelId = 1"), (int)rig.Base.Count("SELECT Id FROM \"Floor\" WHERE HotelId = 1"), hall, "104", order: 4);
        var stay = rig.SeedStay(1, rig.R3, hall, 3, new DateTime(2026, 11, 19, 8, 0, 0), new DateTime(2026, 11, 22, 18, 0, 0));
        foreach (var day in new[] { From.AddDays(2), Today })
        {
            var tx = rig.SeedTx(1, rig.R3, rig.SvcRoom, HallMoney, day, "ROOM_DAY");
            Execute(rig, $"UPDATE \"Transaction\" SET UseReservationRoomId = {stay} WHERE Id = {tx}");
        }

        Execute(rig, $"INSERT INTO \"NightAuditAvailability\" (NightAuditLogId, RoomTypeId, AvailableRooms) SELECT Id, {hall}, 1 FROM \"NightAuditLog\" WHERE HotelId = 1 AND Id IN (SELECT NightAuditLogId FROM \"NightAuditAvailability\")");
    }

    private static void Execute(RevenueReportRig rig, string sql)
    {
        using var command = rig.Base.Connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static async Task<RevenueReportPageDTO<RevenueReportAdrRowDTO>> Adr(RevenueReportRig rig)
        => (await rig.Request().Service.GetAdr(new RevenueReportRangeQuery { FromDate = From, ToDate = Today, PageSize = 50 })).Data;

    private static async Task<RevenueReportPageDTO<RevenueReportRevparRowDTO>> Revpar(RevenueReportRig rig)
        => (await rig.Request().Service.GetRevpar(new RevenueReportRangeQuery { FromDate = From, ToDate = Today, PageSize = 50 })).Data;

    private static async Task<RevenueReportPageDTO<RevenueReportOccupancyRowDTO>> Occupancy(RevenueReportRig rig, int viewMode)
        => (await rig.Request().Service.GetOccupancy(new RevenueReportOccupancyQuery { FromDate = From, ToDate = Today, ViewMode = viewMode, PageSize = 50 })).Data;

    private static async Task<RevenueReportNightAuditDTO> NightAudit(RevenueReportRig rig)
        => (await rig.Request().Service.GetNightAudit(new RevenueReportNightAuditQuery { Date = From.AddDays(2) })).Data;

    [Fact]
    public async Task HoiTruong_DungNgoaiCongSuat_TienRaTruongRieng_TongVanDu()
    {
        using var plain = new RevenueReportRig();
        using var rig = new RevenueReportRig();
        SeedHall(rig, nonLodging: true);

        var adr = await Adr(rig);
        var adrPlain = await Adr(plain);
        adr.Rows.Should().BeEquivalentTo(adrPlain.Rows, o => o.Excluding(x => x.NonLodgingRevenue));
        adr.Total!.Should().BeEquivalentTo(adrPlain.Total!, o => o.Excluding(x => x.NonLodgingRevenue));
        adr.Total!.NonLodgingRevenue.Should().Be(2 * HallMoney);
        adr.Rows.Sum(x => x.NonLodgingRevenue).Should().Be(2 * HallMoney);
        adrPlain.Total!.NonLodgingRevenue.Should().Be(0m);

        var revpar = await Revpar(rig);
        revpar.Rows.Should().BeEquivalentTo((await Revpar(plain)).Rows, o => o.Excluding(x => x.NonLodgingRevenue));
        revpar.Total!.NonLodgingRevenue.Should().Be(2 * HallMoney);

        (await Occupancy(rig, 0)).Rows.Should().BeEquivalentTo((await Occupancy(plain, 0)).Rows);
        (await Occupancy(rig, 1)).Rows.Select(x => x.Label).Should().NotContain("Hoi truong");

        var night = await NightAudit(rig);
        var nightPlain = await NightAudit(plain);
        (night.Available, night.Sold, night.RoomRevenue, night.Adr, night.Revpar, night.OccupancyPercent)
            .Should().Be((nightPlain.Available, nightPlain.Sold, nightPlain.RoomRevenue, nightPlain.Adr, nightPlain.Revpar, nightPlain.OccupancyPercent));
        night.NonLodgingRevenue.Should().Be(HallMoney);
        night.ServiceTotal.Total.Should().Be(nightPlain.ServiceTotal.Total + HallMoney, "tổng doanh thu không đổi nghĩa: vẫn gồm tiền hội trường");

        var detail = await rig.Request().Service.GetOccupancyDetail(new RevenueReportOccupancyDetailQuery { Date = From.AddDays(2), PageSize = 20 });
        detail.Data.Should().NotContain(x => x.RoomTypeName == "Hoi truong");

        var source = await rig.Request().Service.GetRevenueBySource(new RevenueReportSourceQuery { FromDate = From, ToDate = Today, PageSize = 50 });
        var sourcePlain = await plain.Request().Service.GetRevenueBySource(new RevenueReportSourceQuery { FromDate = From, ToDate = Today, PageSize = 50 });
        source.Data.Total!.Nights.Should().Be(sourcePlain.Data.Total!.Nights);
    }

    [Fact]
    public async Task DoiChung_HoiTruongLaLoaiLuuTru_ThiSoCongSuatDoi()
    {
        using var plain = new RevenueReportRig();
        using var rig = new RevenueReportRig();
        SeedHall(rig, nonLodging: false);

        var night = await NightAudit(rig);
        var nightPlain = await NightAudit(plain);
        night.Sold.Should().Be(nightPlain.Sold + 1);
        night.Available.Should().Be(nightPlain.Available + 1);
        night.RoomRevenue.Should().Be(nightPlain.RoomRevenue + HallMoney);
        night.NonLodgingRevenue.Should().Be(0m);
        (await Adr(rig)).Total!.RoomRevenue.Should().Be((await Adr(plain)).Total!.RoomRevenue + 2 * HallMoney);
    }

    [Fact]
    public async Task OLocLoaiPhong_KhongLietKeHoiTruong_DauTrangVanGhiTen()
    {
        using var rig = new RevenueReportRig();
        SeedHall(rig, nonLodging: true);
        var hall = (int)rig.Base.Count("SELECT Id FROM \"RoomType\" WHERE Code = 'HT'");

        var context = (await rig.Request().Service.GetContext()).Data!;
        context.RoomTypes.Select(x => x.Id).Should().Contain(rig.TypeA).And.NotContain(hall);

        var result = await rig.Request().Service.GetOccupancy(new RevenueReportOccupancyQuery { FromDate = From, ToDate = Today, RoomTypeIds = [hall], PageSize = 50 });
        result.Data!.Header.FilterText.Should().Contain("Hoi truong");
    }
}
