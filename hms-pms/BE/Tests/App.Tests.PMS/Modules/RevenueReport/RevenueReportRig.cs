using System.Globalization;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using App.Tests.PMS.Modules.Room;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Application;
using PTCore.Domain.Core;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using HotelEntity = App.Modules.PMS.Domain.Hotel;

namespace App.Tests.PMS.Modules.RevenueReport;

/// <summary>
/// Giàn test HÀNH VI của Báo cáo doanh thu (#46 — A-124 mục 6): SQLite in-memory với model EF THẬT (<see cref="RoomServiceRig"/>), dịch vụ THẬT trên repository CÓ PHẠM VI + VW-01 / VW-02 thật; VW-22 và xuất Excel là giả lập.
/// BỘ DỮ LIỆU GIEO (D = 21/11/2026; khoảng 18…21/11) — số kỳ vọng tính tay ở <see cref="RevenueReportReportsTests"/>:
/// <list type="bullet">
/// <item>Khách sạn 1: loại A (phòng 101, 102), loại B (phòng 103). Nhật ký đóng ngày: 18 Close CÓ số chốt (A = 4, B thiếu dòng ⇒ 0) · 19 Close rồi Reopen · 20 Close KHÔNG số chốt (kèm niêm phong).</item>
/// <item>Phòng-đơn thuê ngày: S1 A Checkout 17→19 · S2 A Checkin 19→22 · S3 B Checkin nhận = trả 21 · S4 A Booked 21→23 · S5 B Cancel 18→20 · S6 thuê GIỜ Checkin 20 22:00 → 21 02:00.</item>
/// <item>Giao dịch: ROOM_DAY 577.500 mỗi ngày 18…21, EAL_OUT 50.000 (18), cặp huỷ ROOM_DAY trang 100 (19), EAL_IN 100.000 + ROOM_HOUR 200.000 + Giảm giá −50.000 + minibar 30.000 lệch 1 đồng + thu tiền mặt 1.000.000 ca 5 (20).</item>
/// <item>Khách sạn 2: phòng-đơn và ROOM_DAY 999.999 ngày 20 — KHÔNG được lọt vào báo cáo của khách sạn 1 (IDOR, A-10).</item>
/// </list>
/// </summary>
public sealed class RevenueReportRig : IDisposable
{
    public const int Dept1 = RoomServiceRig.Dept1;
    public const int Dept2 = RoomServiceRig.Dept2;
    public static readonly DateTime Today = new(2026, 11, 21);
    public static readonly DateTime From = new(2026, 11, 18);
    private const string Stamp = "2026-01-01 00:00:00";

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    public RevenueReportRig()
    {
        Base = new RoomServiceRig();
        SeedHotel(1, Dept1);
        SeedHotel(2, Dept2);
        Base.SeedRaw("TimeSystem", ("HotelId", 1), ("Date", Text(Today)));
        Base.SeedRaw("TimeSystem", ("HotelId", 2), ("Date", Text(Today)));
        (_, _, TypeA) = Base.SeedBasics(1, "1");
        var zone = (int)Base.Count("SELECT Id FROM \"Zone\" WHERE HotelId = 1");
        var floor = (int)Base.Count("SELECT Id FROM \"Floor\" WHERE HotelId = 1");
        TypeB = Base.SeedRoomType(1, "LPB", "Loai B");
        Room101 = Base.SeedRoom(1, zone, floor, TypeA, "101");
        Base.SeedRoom(1, zone, floor, TypeA, "102", order: 2);
        Base.SeedRoom(1, zone, floor, TypeB, "103", order: 3);
        var (zone2, floor2, type2) = Base.SeedBasics(2, "2");
        TypeOther = type2;
        Base.SeedRoom(2, zone2, floor2, type2, "201");

        GroupLe = Base.SeedRaw("PartnerGroup", ("HotelId", 1), ("Code", "LE"), ("Name", "Khách lẻ"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        GroupCty = Base.SeedRaw("PartnerGroup", ("HotelId", 1), ("Code", "CTY"), ("Name", "Công ty"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        GroupOther = Base.SeedRaw("PartnerGroup", ("HotelId", 2), ("Code", "LE"), ("Name", "Khách lẻ 2"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        PartnerLe = Base.SeedRaw("Partner", ("HotelId", 1), ("PartnerGroupId", GroupLe), ("Code", "KL"), ("Name", "Khách lẻ"), ("IsDefault", 1), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        PartnerCty = Base.SeedRaw("Partner", ("HotelId", 1), ("PartnerGroupId", GroupCty), ("Code", "ABC"), ("Name", "Công ty ABC"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        PartnerOther = Base.SeedRaw("Partner", ("HotelId", 2), ("PartnerGroupId", GroupOther), ("Code", "KL"), ("Name", "Khách lẻ 2"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));

        TypeRoom = SeedServiceType(1, "TP", "Tiền phòng", 0);
        TypeDiscount = SeedServiceType(1, "GG", "Giảm giá", 0);
        TypeMinibar = SeedServiceType(1, "MB", "Minibar", 0);
        var typeCash = SeedServiceType(1, "TT", "Thanh toán", 1);
        SvcRoom = SeedService(1, TypeRoom, "TIENPHONG", "Tiền phòng");
        SvcEal = SeedService(1, TypeRoom, "PHUPHI", "Phụ phí sớm muộn");
        SvcHour = SeedService(1, TypeRoom, "THUEGIO", "Thuê giờ");
        SvcDiscount = SeedService(1, TypeDiscount, "GIAMGIA", "Giảm giá toàn đơn");
        SvcMinibar = SeedService(1, TypeMinibar, "NUOC", "Nước suối");
        SvcCash = SeedService(1, typeCash, "TM", "Tiền mặt");
        var type2Room = SeedServiceType(2, "TP", "Tiền phòng 2", 0);
        var svc2 = SeedService(2, type2Room, "TIENPHONG", "Tiền phòng 2");
        Base.SeedRaw("HotelServiceBinding", ("HotelId", 1), ("BindingCode", "ROOM_DAY"), ("ServiceId", SvcRoom), ("CreatedDate", Stamp), ("CreatedUser", 0));

        // Đơn (nhóm / đối tác của ĐƠN — R-15-13-12)
        R1 = SeedReservation(1, "BK-1", GroupLe, PartnerLe, 4);
        R2 = SeedReservation(1, "BK-2", GroupCty, PartnerCty, 3);
        R3 = SeedReservation(1, "BK-3", 999, PartnerLe, 3);           // nhóm không thuộc khách sạn ⇒ «Chưa xếp nhóm»
        R4 = SeedReservation(1, "BK-4", GroupLe, PartnerLe, 1);           // Booked (khối f)
        var rOther = SeedReservation(2, "BK-9", GroupOther, PartnerOther, 3);

        SeedStay(1, R1, TypeA, 4, new DateTime(2026, 11, 17, 14, 0, 0), new DateTime(2026, 11, 19, 12, 0, 0), statusDate: new DateTime(2026, 11, 19));   // S1
        SeedStay(1, R2, TypeA, 3, new DateTime(2026, 11, 19, 14, 0, 0), new DateTime(2026, 11, 22, 12, 0, 0), roomId: Room101);                                          // S2
        SeedStay(1, R3, TypeB, 3, new DateTime(2026, 11, 21, 8, 0, 0), new DateTime(2026, 11, 21, 18, 0, 0));                                          // S3 nhận = trả
        SeedStay(1, R4, TypeA, 1, new DateTime(2026, 11, 21, 14, 0, 0), new DateTime(2026, 11, 23, 12, 0, 0));                                         // S4 Booked
        SeedStay(1, R3, TypeB, 2, new DateTime(2026, 11, 18, 14, 0, 0), new DateTime(2026, 11, 20, 12, 0, 0));                                         // S5 Cancel
        SeedStay(1, R3, TypeB, 3, new DateTime(2026, 11, 20, 22, 0, 0), new DateTime(2026, 11, 21, 2, 0, 0), rental: 1);                               // S6 thuê giờ
        SeedStay(2, rOther, type2, 3, new DateTime(2026, 11, 18, 14, 0, 0), new DateTime(2026, 11, 22, 12, 0, 0));                                     // khách sạn 2

        // Nhật ký đóng ngày (VW-14)
        var close18 = SeedLog(1, From, 0);
        Base.SeedRaw("NightAuditAvailability", ("NightAuditLogId", close18), ("RoomTypeId", TypeA), ("AvailableRooms", 4));
        SeedLog(1, From.AddDays(1), 0);
        SeedLog(1, From.AddDays(1), 1);
        Close20 = SeedLog(1, From.AddDays(2), 0, seal: true);

        // Giao dịch (VW-05)
        SeedTx(1, R1, SvcRoom, 577_500m, From, "ROOM_DAY");
        SeedTx(1, R1, SvcEal, 50_000m, From, "EAL_OUT");
        SeedTx(1, R2, SvcRoom, 577_500m, From.AddDays(1), "ROOM_DAY");
        var root = SeedTx(1, R2, SvcRoom, 577_500m, From.AddDays(1), "ROOM_DAY", page: 100);
        SeedTx(1, R2, SvcRoom, -577_500m, From.AddDays(1), "ROOM_DAY", page: 100, referentType: 1, referentId: root);
        SeedTx(1, R2, SvcRoom, 577_500m, From.AddDays(2), "ROOM_DAY");
        SeedTx(1, R2, SvcEal, 100_000m, From.AddDays(2), "EAL_IN");
        SeedTx(1, R2, SvcHour, 200_000m, From.AddDays(2), "ROOM_HOUR");
        SeedTx(1, R2, SvcDiscount, -50_000m, From.AddDays(2), null, discount: true);
        SeedTx(1, R3, SvcMinibar, 30_000m, From.AddDays(2), null, firstTax: 27_000m, tax: 2_999m);
        SeedTx(1, R2, SvcCash, -1_000_000m, From.AddDays(2), null, nature: 1, cash: true, shiftId: 5);
        SeedTx(1, R2, SvcRoom, 577_500m, Today, "ROOM_DAY");
        SeedTx(2, rOther, svc2, 999_999m, From.AddDays(2), "ROOM_DAY");
    }

    public RoomServiceRig Base { get; }
    public int TypeA { get; }
    public int TypeB { get; }
    public int TypeOther { get; }
    public int Room101 { get; }
    public int GroupLe { get; }
    public int GroupCty { get; }
    public int GroupOther { get; }
    public int PartnerLe { get; }
    public int PartnerCty { get; }
    public int PartnerOther { get; }
    public int TypeRoom { get; }
    public int TypeDiscount { get; }
    public int TypeMinibar { get; }
    public int SvcRoom { get; }
    public int SvcEal { get; }
    public int SvcHour { get; }
    public int SvcDiscount { get; }
    public int SvcMinibar { get; }
    public int SvcCash { get; }
    public int R1 { get; }
    public int R2 { get; }
    public int R3 { get; }
    public int R4 { get; }
    public int Close20 { get; }

    /// <summary>Hàm làm gì: dựng MỘT request (một DbContext, một ngữ cảnh khách sạn) với dịch vụ THẬT. Tham số: đơn vị của vai trò; VW-22 giả (tuỳ chọn); log lỗi (tuỳ chọn). Tác dụng phụ: không.</summary>
    public RevenueReportRequest Request(int departmentId = Dept1, IFolioBalanceView? balances = null, bool failLog = false, Func<IEInvoiceReportView, IEInvoiceReportView>? invoiceView = null, IUserMappingService? userMapping = null)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Base.Users, Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;
        var user = new FakeCurrentUserService(departmentId) { UserId = RoomServiceRig.ActorId };
        var journal = new List<string>();
        var log = new Mock<ILogService>();
        var real = new LogService(new LogRepository(db, _cache), user);
        log.Setup(x => x.AddLogAsync(It.IsAny<string>(), It.IsAny<long>(), It.IsAny<string>(), It.IsAny<LogType>(), It.IsAny<bool>()))
            .Returns((string o, long id, string a, LogType t, bool s) => { journal.Add("log"); return failLog ? throw new InvalidOperationException("log down") : real.AddLogAsync(o, id, a, t, s); });
        var export = new Mock<IExportService>();
        export.Setup(x => x.ExportRowsAsync(It.IsAny<IReadOnlyList<It.IsAnyType>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() => journal.Add("export"))
            .ReturnsAsync(APIResponseWith<ExportFileDto>.StatusOk(new ExportFileDto { FileName = "x.xlsx", Content = [1] }));
        var bills = new Mock<IFolioBalanceView>();
        bills.Setup(x => x.GetBillsAsync(It.IsAny<FolioBillQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((FolioBillQuery q, CancellationToken _) => new FolioBillPageResult { IsAccepted = true, Items = q.ReservationIds.Contains(R4) ? [new FolioBillBalance(R4, null, 1, 0m, -300_000m, -300_000m, 1, true)] : [], Total = q.ReservationIds.Contains(R4) ? 1 : 0 });

        var timeView = new TimeSystemView(new TimeSystemRepository(db, _cache, hotel), hotel);
        var rooms = new RoomRepository(db, _cache, hotel);
        var roomTypes = new RoomTypeRepository(db, _cache, hotel);
        var reservationRooms = new ReservationRoomRepository(db, _cache, hotel);
        var availability = new ReservationAvailability(rooms, roomTypes, new ZoneRepository(db, _cache, hotel), new RoomBlockRepository(db, _cache, hotel), reservationRooms, timeView);
        var logger = new ListLogger<RevenueReportService>();
        IEInvoiceReportView invoices = new EInvoiceReportView(new EInvoiceRepository(db, _cache, hotel), new EInvoiceReservationRepository(db, _cache, hotel), new EInvoiceTaxSummaryRepository(db, _cache, hotel));
        var service = new RevenueReportService(
            logger, new TransactionRepository(db, _cache, hotel), reservationRooms, new ReservationRepository(db, _cache, hotel), new NightAuditLogRepository(db, _cache, hotel),
            new NightAuditAvailabilityRepository(db, _cache), roomTypes, rooms, new ServiceRepository(db, _cache, hotel), new ServiceTypeRepository(db, _cache, hotel),
            new HotelServiceBindingRepository(db, _cache, hotel), new PartnerRepository(db, _cache, hotel), new PartnerGroupRepository(db, _cache, hotel),
            new PartnerReceiptRepository(db, _cache, hotel), new HotelRepository(db, _cache), hotel, timeView, availability, balances ?? bills.Object,
            log.Object, export.Object, user, userMapping ?? new NoOpUserMappingService(),
            invoiceView?.Invoke(invoices) ?? invoices,
            new EInvoiceReservationRepository(db, _cache, hotel));
        return new RevenueReportRequest(service, export, log, logger, journal);
    }

    /// <summary>Số dòng nhật ký lõi (adm.Log) đã ghi.</summary>
    public long Logs() => Base.Count("SELECT COUNT(*) FROM \"Log\"");

    /// <summary>Hàm làm gì: nhân bản MỘT dòng <paramref name="count"/> lần bằng SQL (đọc cột qua PRAGMA, cột ghi đè là biểu thức SQL theo biến <c>i</c>) — dựng nhanh dữ liệu lớn cho test trần. Tác dụng phụ: ghi CSDL.</summary>
    public void Clone(string table, int id, int count, params (string Column, string Expression)[] overrides)
    {
        var columns = new List<string>();
        using (var cmd = Base.Connection.CreateCommand())
        {
            cmd.CommandText = $"PRAGMA table_info(\"{table}\")";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                if (!string.Equals(reader.GetString(1), "Id", StringComparison.Ordinal))
                    columns.Add(reader.GetString(1));
        }

        var map = overrides.ToDictionary(x => x.Column, x => x.Expression, StringComparer.Ordinal);
        var select = string.Join(", ", columns.Select(c => map.TryGetValue(c, out var e) ? e : $"t.\"{c}\""));
        Base.Execute($"WITH RECURSIVE n(i) AS (SELECT 1 UNION ALL SELECT i + 1 FROM n WHERE i < {count}) INSERT INTO \"{table}\" ({string.Join(", ", columns.Select(c => $"\"{c}\""))}) SELECT {select} FROM \"{table}\" t, n WHERE t.Id = {id}");
    }

    public static string Text(DateTime value) => value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    private static string Dec(decimal value) => value.ToString("0.0###", CultureInfo.InvariantCulture);

    private int SeedServiceType(int hotelId, string code, string name, int nature)
        => Base.SeedRaw("ServiceType", ("HotelId", hotelId), ("Code", code), ("Name", name), ("Nature", nature), ("RequireRoom", 0), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));

    private int SeedService(int hotelId, int typeId, string code, string name)
        => Base.SeedRaw("Service", ("HotelId", hotelId), ("ServiceTypeId", typeId), ("Code", code), ("Name", name), ("Price", "0.0"), ("TaxRate", "0.0"), ("ServiceCharge", "0.0"), ("IsNET", 1), ("BillType", 0),
            ("IsAllowEditPrice", 1), ("IsDiscountTrans", 0), ("IsCash", 0), ("RequirePaymentRef", 0), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));

    private int SeedReservation(int hotelId, string reference, int groupId, int partnerId, int status)
        => Base.SeedRaw("Reservation", ("HotelId", hotelId), ("BookingReference", reference), ("Status", status), ("PartnerId", partnerId), ("PartnerGroupId", groupId),
            ("OrdererFullName", "Người đặt " + reference), ("RentalType", 0), ("IsHold", 0), ("CreatedDate", Stamp), ("CreatedUser", 0));

    internal int SeedStay(int hotelId, int reservationId, int typeId, int status, DateTime checkIn, DateTime checkOut, int rental = 0, DateTime? statusDate = null, int? roomId = null)
        => Base.SeedRaw("ReservationRoom", ("ReservationId", reservationId), ("HotelId", hotelId), ("RoomTypeId", typeId), ("RoomId", roomId), ("Status", status), ("RentalType", rental),
            ("CheckInTime", Text(checkIn)), ("CheckOutTime", Text(checkOut)), ("Adults", 1), ("IsDefaultPrice", 1), ("Price", "0.0"),
            ("StatusDateSystem", statusDate is { } d ? d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null), ("CreatedDate", Stamp), ("CreatedUser", 0));

    private int SeedLog(int hotelId, DateTime day, int action, bool seal = false)
        => Base.SeedRaw("NightAuditLog", ("HotelId", hotelId), ("Date", Text(day)), ("Action", action), ("UserId", 3), ("CreatedDate", Text(day.AddDays(1).AddHours(1))), ("Note", null),
            ("CheckCount", seal ? 12 : (int?)null), ("WarningCount", seal ? 2 : (int?)null), ("CheckSummary", seal ? "NA-01:W:1:khac=1:;NA-05:H:1:u3=1:" : null), ("CheckDurationMs", seal ? 1250 : (int?)null),
            ("SealTransactionCount", seal ? 6 : (int?)null), ("SealRevenue", seal ? "857500.0" : null), ("SealPayment", seal ? "-1000000.0" : null), ("SealCash", seal ? "-1000000.0" : null));

    internal int SeedTx(int hotelId, int reservationId, int serviceId, decimal total, DateTime day, string? binding, int page = 1, int? referentType = null, int? referentId = null,
        bool discount = false, decimal? firstTax = null, decimal tax = 0m, int nature = 0, bool cash = false, int? shiftId = null)
        => Base.SeedRaw("Transaction", ("HotelId", hotelId), ("ReservationId", reservationId), ("RoomId", hotelId == 1 ? Room101 : (int?)null), ("ServiceId", serviceId), ("ServiceName", "DV " + serviceId),
            ("BindingCode", binding), ("IsDiscountTrans", discount ? 1 : 0), ("Nature", nature), ("PaymentKind", nature == 1 ? 0 : (int?)null), ("IsCash", cash ? 1 : 0), ("BillType", 0), ("Page", page),
            ("Price", Dec(total)), ("Quantity", "1.0"), ("TaxRate", "0.0"), ("ServiceRate", "0.0"), ("TotalDiscount", "0.0"), ("TotalFirstTax", Dec(firstTax ?? total)), ("TotalService", "0.0"),
            ("TotalTax", Dec(tax)), ("Total", Dec(total)), ("IsNET", 0), ("ReferentType", referentType), ("ReferentId", referentId), ("DateSystem", Text(day.Date)), ("ShiftId", shiftId),
            ("PostMode", 0), ("HasRealCash", 1), ("CreatedDate", Text(day.Date.AddHours(10))), ("CreatedUser", 0));

    private void SeedHotel(int id, int departmentId)
    {
        using var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).Options);
        db.Set<HotelEntity>().Add(new HotelEntity
        {
            Id = id, Code = "H" + id, Name = "Khách sạn " + id, DepartmentMappingId = departmentId, SettingCheckInTime = "14:00", SettingCheckOutTime = "12:00", CreatedDate = Today,
            Address = "Số " + id, CompanyReportTitle1 = "Công ty " + id,
        });
        db.SaveChanges();
    }

    public void Dispose()
    {
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        Base.Dispose();
    }
}
