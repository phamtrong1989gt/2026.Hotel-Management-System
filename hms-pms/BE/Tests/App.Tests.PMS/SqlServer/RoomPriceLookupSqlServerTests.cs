using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Tests.PMS.SqlServer;

/// <summary>
/// Tra giá giờ và phụ phí của nhiều phòng MỘT lượt trên SQL Server THẬT (Folio #106): câu lọc theo tập (loại phòng, nhóm, ngày) dịch và chạy được, kể cả so cột <c>date</c> của giá ngày với tham số ngày giờ; hai ngày trong cùng một lượt không lẫn giá.
/// Cần biến môi trường <c>TEST_PMS_SQLSERVER</c> (xem <see cref="PmsSqlServerDatabase"/>); vắng ⇒ BỎ QUA có lý do, KHÔNG phải «xanh».
/// </summary>
public sealed class RoomPriceLookupSqlServerTests
{
    private static readonly DateTime Monday = new(2026, 11, 30);

    [SkippableFact]
    public async Task TraMotLuot_NhieuLoaiPhong_HaiNgay_DungGia()
    {
        PmsSqlServerDatabase.ServerOrSkip();
        await using var database = await PmsSqlServerDatabase.CreateAsync("pms_tra_gia", readCommittedSnapshot: true);
        var context = new FixedHotelContext(1);
        await using var db = database.NewContext(context);
        var hotel = new Hotel { Code = "H1", Name = "Khách sạn 1", TaxCode = "0100000000", SettingCheckInTime = "14:00", SettingCheckOutTime = "12:00", MinutesBlock = 10, CreatedDate = Monday };
        var types = new[] { "LA", "LB" }.Select(x => new RoomType { HotelId = 1, Code = x, Name = "Loại " + x, CreatedDate = Monday }).ToList();
        var group = new PartnerGroup { HotelId = 1, Code = "LE", Name = "Khách lẻ", Status = true, CreatedDate = Monday };
        db.AddRange(hotel, types[0], types[1], group, new TicketPriceHourSetting { HotelId = 1, HourTierMode = EHourTierMode.SmallestNotBelow, HourToDayAfterHours = 3, CreatedDate = Monday });
        await db.SaveChangesAsync();
        hotel.Id.Should().Be(1, "ngữ cảnh của test cố định khách sạn 1");
        foreach (var (type, price) in new[] { (types[0], 200_000m), (types[1], 300_000m) })
        {
            var hours = new TicketPriceForHour { HotelId = 1, RoomTypeId = type.Id, PartnerGroupId = group.Id, Name = "Giờ " + type.Code, IsActive = true, CreatedDate = Monday };
            var fees = new TicketPriceEALCheckIn { HotelId = 1, RoomTypeId = type.Id, PartnerGroupId = group.Id, Name = "Phí " + type.Code, IsActive = true, CreatedDate = Monday };
            db.AddRange(hours, fees);
            await db.SaveChangesAsync();
            db.AddRange(new TicketPriceForHourItem { TicketPriceForHourId = hours.Id, Hour = 2, PriceMonday = price, PriceTuesday = price + 1 },
                new TicketPriceEALCheckInItem { TicketPriceEALCheckInId = fees.Id, Type = ETicketPriceEALCheckInItemType.CheckInSom, Hour = 2, PriceMonday = price / 10 },
                new TicketPriceEALCheckInItem { TicketPriceEALCheckInId = fees.Id, Type = ETicketPriceEALCheckInItemType.CheckOutMuon, Hour = 2, PriceMonday = price / 5 },
                new TicketPriceForDay { HotelId = 1, RoomTypeId = type.Id, PartnerGroupId = group.Id, Date = Monday, Price = price * 4, CreatedDate = Monday },
                new TicketPriceForDay { HotelId = 1, RoomTypeId = type.Id, PartnerGroupId = group.Id, Date = Monday.AddDays(1), Price = price * 5, CreatedDate = Monday });
            await db.SaveChangesAsync();
        }

        var cache = new MemoryCache(new MemoryCacheOptions());
        var settings = new TicketPriceHourSettingRepository(db, cache, context);
        var roomTypes = new RoomTypeRepository(db, cache, context);
        var groups = new PartnerGroupRepository(db, cache, context);
        IHourPriceLookup hourPrices = new HourPriceLookup(new TicketPriceForHourRepository(db, cache, context), new TicketPriceForHourItemRepository(db, cache), settings, new TicketPriceForDayRepository(db, cache, context), roomTypes, groups, new HotelRepository(db, cache), context);
        IEarlyLatePriceLookup surcharges = new EarlyLatePriceLookup(new TicketPriceEALCheckInRepository(db, cache, context), new TicketPriceEALCheckInItemRepository(db, cache), settings, roomTypes, groups, new HotelRepository(db, cache));
        HourPriceRequest Hour(RoomType type, int minutes, int days) => new(1, type.Id, group.Id, minutes, Monday.AddDays(days).AddHours(9));
        EarlyLatePriceRequest Fee(RoomType type, int kind) => new(1, type.Id, group.Id, kind, 70, Monday);

        var hourly = await hourPrices.LookupManyAsync([Hour(types[1], 70, 0), Hour(types[0], 70, 1), Hour(types[0], 610, 0), Hour(types[1], 610, 1), Hour(types[0], 610, 2)]);
        var fee = await surcharges.LookupManyAsync([Fee(types[1], 1), Fee(types[0], 0), Fee(types[0], 1)]);

        hourly.Select(x => (x.Reason, x.Price, x.PriceBasis)).Should().Equal([
            (null, 300_000m, "Hour"), (null, 200_001m, "Hour"), (null, 800_000m, "Day"), (null, 1_500_000m, "Day"), (HourPriceResult.MissingDayPrice, null, null)]);
        fee.Select(x => (x.Reason, x.Price)).Should().Equal([(null, 60_000m), (null, 20_000m), (null, 40_000m)]);
    }
}
