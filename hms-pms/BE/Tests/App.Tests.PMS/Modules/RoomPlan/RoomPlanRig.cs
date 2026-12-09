using App.Modules.PMS.Application;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Reservation;
using Microsoft.Extensions.Caching.Memory;

namespace App.Tests.PMS.Modules.RoomPlan;

/// <summary>
/// Giàn test HÀNH VI của Sơ đồ phòng (#29): dựng trên <see cref="ReservationRig"/> (SQLite in-memory, model EF thật, ngày hệ thống <see cref="ReservationRig.Today"/>, khách sạn 1 có phòng 101 / 102, khách sạn 2 có phòng 201)
/// và dùng CHÍNH <see cref="ReservationService"/> THẬT của #28 làm CMD-01 theo phòng (DEV CHỐT 3 — không giả lập luật tạo đơn). Chỉ ĐỌC giàn của #28, không sửa.
/// </summary>
public sealed class RoomPlanRig : IDisposable
{
    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    public RoomPlanRig() => Booking = new ReservationRig();

    /// <summary>Giàn của #28 (dữ liệu gieo + dịch vụ Đặt phòng thật).</summary>
    public ReservationRig Booking { get; }

    public static DateTime Today => ReservationRig.Today;

    /// <summary>Hàm làm gì: dựng MỘT request (một DbContext, một ngữ cảnh khách sạn) gồm dịch vụ Sơ đồ phòng + dịch vụ Đặt phòng cùng DbContext. Tác dụng phụ: không.</summary>
    /// <param name="departmentId">Đơn vị của vai trò (Dept1 = khách sạn 1, Dept2 = khách sạn 2).</param>
    /// <returns>Request.</returns>
    public (RoomPlanService Service, ReservationRequest Inner, NightAuditProbe Check) Request(int departmentId = ReservationRig.Dept1)
    {
        var inner = Booking.Request(departmentId);
        var db = inner.Db;
        var hotel = inner.Hotel;
        var rooms = new RoomRepository(db, _cache, hotel);
        var zones = new ZoneRepository(db, _cache, hotel);
        var floors = new FloorRepository(db, _cache, hotel);
        var types = new RoomTypeRepository(db, _cache, hotel);
        var blocks = new RoomBlockRepository(db, _cache, hotel);
        var reservationRooms = new ReservationRoomRepository(db, _cache, hotel);
        var timeView = new TimeSystemView(new TimeSystemRepository(db, _cache, hotel), hotel);
        var availability = new ReservationAvailability(rooms, types, zones, blocks, reservationRooms, timeView);
        var service = new RoomPlanService(
            new ListLogger<RoomPlanService>(), rooms, zones, floors, types, blocks, reservationRooms, new ReservationRepository(db, _cache, hotel), new PartnerRepository(db, _cache, hotel),
            new PartnerGroupRepository(db, _cache, hotel), new RoomAdvancedNoteRepository(db, _cache), new AdvancedNoteRepository(db, _cache, hotel), new HotelRepository(db, _cache), hotel,
            timeView, availability, inner.Service, inner.Service);
        var check = new NightAuditProbe(new RoomPlanBlockOverdueNightAuditCheck(blocks, rooms, zones, floors, hotel), hotel);
        return (service, inner, check);
    }

    /// <summary>Gieo một khoá phòng (mặc định OutOfOrder từ hôm nay, dự kiến mở lại sau 2 ngày, chưa đóng).</summary>
    public int SeedBlock(int roomId, DateTime? start = null, DateTime? plannedEnd = null, DateTime? actualEnd = null, int type = 0, int hotelId = 1, int createdUser = 0)
        => Booking.Base.SeedRaw("RoomBlock", ("HotelId", hotelId), ("RoomId", roomId), ("Type", type), ("Reason", "Hỏng điều hoà"),
            ("StartDate", ReservationRig.Text((start ?? Today).Date)), ("PlannedEndDate", plannedEnd is { } p ? ReservationRig.Text(p.Date) : type == 0 ? ReservationRig.Text(Today.AddDays(2)) : null),
            ("ActualEndDate", actualEnd is { } a ? ReservationRig.Text(a.Date) : null), ("CreatedDate", ReservationRig.Text(Today)), ("CreatedUser", createdUser));

    /// <summary>Đặt trạng thái buồng phòng của phòng (0 Dirty … 4 DoNotDisturb).</summary>
    public void SetHousekeeping(int roomId, int status) => Booking.Base.Execute($"UPDATE \"Room\" SET HousekeepingStatus = {status} WHERE Id = {roomId}");

    public void Dispose()
    {
        _cache.Dispose();
        Booking.Dispose();
    }
}
