using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.Modules.Reservation;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;

namespace App.Tests.PMS.Modules.RoomPlan;

/// <summary>Hàng công suất của Sơ đồ phòng BỎ loại Không lưu trú (A-238, R-02-04-24) — cùng tập với Tổng quan; hội trường vẫn có ở khối Chưa gán phòng.</summary>
public sealed class RoomPlanNonLodgingTests : IDisposable
{
    private readonly RoomPlanRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task HangCongSuat_MuoiPhongO_MotHoiTruong_GiuNam_LaNamTrenMuoi()
    {
        var r = _rig.Booking;
        var d = RoomPlanRig.Today;
        for (var i = 3; i <= 10; i++)
            r.Base.SeedRoom(1, r.Zone, r.Floor, r.Type, $"1{i:00}", order: i);
        var hall = r.Base.SeedRoomType(1, "HT", "Hoi truong");
        r.Base.Execute($"UPDATE \"RoomType\" SET IsNonLodging = 1 WHERE Id = {hall}");
        r.Base.SeedRoom(1, r.Zone, r.Floor, hall, "901", order: 90);
        for (var i = 0; i < 5; i++)
            r.SeedBooking($"BK-N{i}", roomId: null, checkIn: d.AddHours(14));
        r.SeedBooking("BK-HT", roomId: null, checkIn: d.AddHours(14), typeId: hall);

        var (service, inner, _) = _rig.Request();
        var calendar = await service.GetCalendar(new RoomPlanCalendarQuery { FromDate = d, Days = 7 });

        calendar.Status.Should().BeTrue(calendar.Message);
        var today = calendar.Data!.Occupancy[0];
        (today.HeldRooms, today.TotalRooms).Should().Be((5, 10));
        today.Percent.Should().Be(50m);
        calendar.Data.Unassigned.Single(x => x.RoomTypeId == hall).Cells[0].DayCount.Should().Be(1, "phòng hội trường vẫn hiện ở khối Chưa gán phòng");

        // Cùng tập với Tổng quan: VW-02 bỏ loại Không lưu trú theo đúng hàm dùng chung NonLodgingRooms.
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var excluded = await NonLodgingRooms.TypeIdsAsync(new RoomTypeRepository(inner.Db, cache, inner.Hotel), CancellationToken.None);
        excluded.Should().Equal(hall);
    }
}
