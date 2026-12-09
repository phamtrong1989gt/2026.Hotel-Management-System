using System.Globalization;
using System.Linq.Expressions;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using App.Tests.PMS.Modules.Room;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Application;
using PTCore.Domain.Core;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Category.Domain;
using PTCore.Modules.Category.Persistence;
using HotelEntity = App.Modules.PMS.Domain.Hotel;

namespace App.Tests.PMS.Modules.GuestReport;

/// <summary>
/// Giàn test HÀNH VI của Báo cáo khách (#48 — DEV CHỐT 9): SQLite in-memory với model EF THẬT (<see cref="RoomServiceRig"/>), dịch vụ THẬT trên repository CÓ PHẠM VI + VW-01 / VW-20 / VW-22 thật;
/// VW-09 (hồ sơ khách), quốc tịch của lõi và xuất Excel là giả lập. BỘ DỮ LIỆU GIEO (D = 21/11/2026; kỳ 18…21/11) — số kỳ vọng tính tay ở <see cref="GuestReportReportsTests"/>:
/// <list type="bullet">
/// <item>Khách sạn 1: loại A «Loai 1» (phòng 101, 102), loại B (phòng 103); nhóm LE / CTY; đối tác KL (LE) / ABC (CTY).</item>
/// <item>Phòng-đơn: S1 R1 A 101 Checkout 16→18 (trả ĐÚNG Từ) · S2 R2 A 102 Checkin 19→22 · S3 R1 B 103 Checkout 20→20 (0 đêm) · S4 R4 A Booked 21→23 (đơn TẠM GIỮ) · S5 R3 B Cancel 19→20 ·
/// S6 R3 A NoShow 18→19 · S7 R1 B 103 Checkout thuê GIỜ 19 22:00→20 02:00 · S9 R2 B Checkout 19→20 CHƯA xếp phòng, CHƯA gán khách.</item>
/// <item>Dòng khách: S1 C1 (VN, hạng Vàng) · S1 C2 (US) đã GỠ 17/11 · S2 C1 (trùng) · S2 C3 (ẩn danh) · S3 C4 (FR, chưa hạng) · S7 C5 (US, hạng Bạc nổi bật).</item>
/// <item>Giao dịch doanh thu: T1 ROOM_DAY 500.000 (18) · T2 minibar 30.000 lệch 1 đồng + 2 dòng sản phẩm (20) · T3/T4 cặp huỷ ROOM_DAY 600.000 trang 100 (19) · T5 ghi lại ROOM_DAY 600.000 (19) ·
/// T6 giảm giá −50.000 (20) · T7 CANCEL_FEE 200.000 S5 (19) · T8 CANCEL_FEE 100.000 S6 (21 = D) · T9 EAL_OUT 50.000 R2 (17, ngoài kỳ).</item>
/// <item>Thanh toán: P1 TM −1.000.000 ca 5 (18) · P2/P3 cặp huỷ đặt cọc TM 500.000 ca 6 → 7 (19) · P4 CK −300.000 không ca, sổ quỹ chung (20) · P5 hoàn TM +100.000 ca 7 (21) ·
/// P6 ghi công nợ KL −400.000 (20) · P7/P8 cặp huỷ TM 200.000 ca 5 → 8, dòng đảo dấu KHÔNG có tiền thật (19).</item>
/// <item>Khách sạn 2: phòng-đơn + khách + ROOM_DAY 999.999 — KHÔNG được lọt vào báo cáo của khách sạn 1 (IDOR, A-10).</item>
/// </list>
/// </summary>
public sealed class GuestReportRig : IDisposable
{
    public const int Dept1 = RoomServiceRig.Dept1;
    public const int Dept2 = RoomServiceRig.Dept2;
    public static readonly DateTime Today = new(2026, 11, 21);
    public static readonly DateTime From = new(2026, 11, 18);
    public const int NatVn = 1, NatUs = 2, NatFr = 3;
    public const int C1 = 1001, C2 = 1002, C3 = 1003, C4 = 1004, C5 = 1005, C9 = 1009;
    private const string Stamp = "2026-01-01 00:00:00";

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    public GuestReportRig()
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
        Room102 = Base.SeedRoom(1, zone, floor, TypeA, "102", order: 2);
        Room103 = Base.SeedRoom(1, zone, floor, TypeB, "103", order: 3);
        var (zone2, floor2, type2) = Base.SeedBasics(2, "2");
        TypeOther = type2;
        var room201 = Base.SeedRoom(2, zone2, floor2, type2, "201");

        GroupLe = Base.SeedRaw("PartnerGroup", ("HotelId", 1), ("Code", "LE"), ("Name", "Khách lẻ"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        GroupCty = Base.SeedRaw("PartnerGroup", ("HotelId", 1), ("Code", "CTY"), ("Name", "Công ty"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        var group2 = Base.SeedRaw("PartnerGroup", ("HotelId", 2), ("Code", "LE"), ("Name", "Khách lẻ 2"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        PartnerKl = Base.SeedRaw("Partner", ("HotelId", 1), ("PartnerGroupId", GroupLe), ("Code", "KL"), ("Name", "Khách lẻ"), ("IsDefault", 1), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        PartnerAbc = Base.SeedRaw("Partner", ("HotelId", 1), ("PartnerGroupId", GroupCty), ("Code", "ABC"), ("Name", "Công ty ABC"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        PartnerOther = Base.SeedRaw("Partner", ("HotelId", 2), ("PartnerGroupId", group2), ("Code", "KL"), ("Name", "Khách lẻ 2"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        ClassGold = Base.SeedRaw("GuestClass", ("HotelId", 1), ("Code", "VANG"), ("Name", "Hạng Vàng"), ("IsHighlighted", 0), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        ClassSilver = Base.SeedRaw("GuestClass", ("HotelId", 1), ("Code", "BAC"), ("Name", "Hạng Bạc"), ("IsHighlighted", 1), ("Status", 0), ("CreatedDate", Stamp), ("CreatedUser", 0));

        var typeRoom = SeedServiceType(1, "TP", "Tiền phòng", 0);
        var typeOther = SeedServiceType(1, "DV", "Dịch vụ", 0);
        var typePay = SeedServiceType(1, "TT", "Thanh toán", 1);
        SvcRoom = SeedService(1, typeRoom, "TIENPHONG", "Tiền phòng");
        SvcEal = SeedService(1, typeRoom, "PHUPHI", "Phụ phí");
        SvcFee = SeedService(1, typeOther, "PHIHUY", "Phí huỷ");
        SvcMinibar = SeedService(1, typeOther, "MINIBAR", "Minibar", billItems: true);
        SvcDiscount = SeedService(1, typeOther, "GIAMGIA", "Giảm giá");
        SvcCash = SeedService(1, typePay, "TM", "Tiền mặt", cash: true);
        SvcTransfer = SeedService(1, typePay, "CK", "Chuyển khoản");
        SvcDebt = SeedService(1, typePay, "CONGNO", "Ghi công nợ");
        TypeRevenueOther = typeOther;
        var svc2 = SeedService(2, SeedServiceType(2, "TP", "Tiền phòng 2", 0), "TIENPHONG", "Tiền phòng 2");
        Base.SeedRaw("HotelServiceBinding", ("HotelId", 1), ("BindingCode", "ROOM_DAY"), ("ServiceId", SvcRoom), ("CreatedDate", Stamp), ("CreatedUser", 0));

        R1 = SeedReservation(1, "BK-1", GroupLe, PartnerKl, 4, new DateTime(2026, 11, 10, 9, 0, 0));
        R2 = SeedReservation(1, "BK-2", GroupCty, PartnerAbc, 3, new DateTime(2026, 11, 18, 23, 30, 0));
        R3 = SeedReservation(1, "BK-3", GroupLe, PartnerKl, 2, new DateTime(2026, 11, 17, 9, 0, 0));
        R4 = SeedReservation(1, "BK-4", GroupLe, PartnerKl, 1, new DateTime(2026, 11, 21, 0, 20, 0), hold: true);
        ROther = SeedReservation(2, "BK-9", group2, PartnerOther, 4, new DateTime(2026, 11, 19, 9, 0, 0));

        S1 = SeedStay(1, R1, TypeA, 4, At(16, 14), At(18, 12), Room101);
        S2 = SeedStay(1, R2, TypeA, 3, At(19, 14), At(22, 12), Room102);
        S3 = SeedStay(1, R1, TypeB, 4, At(20, 8), At(20, 18), Room103);
        S4 = SeedStay(1, R4, TypeA, 1, At(21, 14), At(23, 12), null);
        S5 = SeedStay(1, R3, TypeB, 2, At(19, 14), At(20, 12), null);
        S6 = SeedStay(1, R3, TypeA, 0, At(18, 14), At(19, 12), null);
        S7 = SeedStay(1, R1, TypeB, 4, At(19, 22), At(20, 2), Room103, rental: 1);
        S9 = SeedStay(1, R2, TypeB, 4, At(19, 14), At(20, 12), null);
        var sOther = SeedStay(2, ROther, type2, 4, At(18, 14), At(20, 12), room201);

        SeedGuest(1, S1, C1, At(16, 14), null);
        SeedGuest(1, S1, C2, At(16, 14), At(17, 10));          // đã gỡ TRƯỚC Từ ⇒ không tính (R-15-14-11)
        SeedGuest(1, S2, C1, At(19, 14), null);                 // trùng C1 ⇒ đếm một lần (R-15-14-12)
        SeedGuest(1, S2, C3, At(19, 15), null);                 // ẩn danh
        SeedGuest(1, S3, C4, At(20, 8), null);
        SeedGuest(1, S7, C5, At(19, 22), null);
        SeedGuest(2, sOther, C9, At(18, 14), null);

        // ── Giao dịch doanh thu ──
        T1 = SeedTx(1, R1, SvcRoom, 500_000m, 18, "ROOM_DAY", room: Room101, use: S1);
        T2 = SeedTx(1, R1, SvcMinibar, 30_000m, 20, null, room: Room103, use: S3, firstTax: 27_000m, tax: 2_999m, billItems: true, note: "khách gọi thêm");
        Base.SeedRaw("TransactionItem", ("HotelId", 1), ("TransactionId", T2), ("ProductId", 1), ("ProductName", "Coca"), ("Quantity", "2.0"), ("Price", "10000.0"), ("Total", "20000.0"), ("CreatedDate", Stamp), ("CreatedUser", 0));
        Base.SeedRaw("TransactionItem", ("HotelId", 1), ("TransactionId", T2), ("ProductId", 2), ("ProductName", "Nước suối"), ("Quantity", "1.0"), ("Price", "10000.0"), ("Total", "10000.0"), ("CreatedDate", Stamp), ("CreatedUser", 0));
        var t3 = SeedTx(1, R2, SvcRoom, 600_000m, 19, "ROOM_DAY", room: Room102, use: S2, page: 100);
        SeedTx(1, R2, SvcRoom, -600_000m, 19, "ROOM_DAY", room: Room102, use: S2, page: 100, referentType: 1, referentId: t3);
        SeedTx(1, R2, SvcRoom, 600_000m, 19, "ROOM_DAY", room: Room102, use: S2, referentType: 3, referentId: t3);
        SeedTx(1, R2, SvcDiscount, -50_000m, 20, null, room: Room102, discount: true);
        SeedTx(1, R3, SvcFee, 200_000m, 19, "CANCEL_FEE", use: S5);
        SeedTx(1, R3, SvcFee, 100_000m, 21, "CANCEL_FEE", use: S6);
        SeedTx(1, R2, SvcEal, 50_000m, 17, "EAL_OUT", room: Room102, use: S2);

        // ── Thanh toán (Payment / Deposit / Refund lưu âm / dương — DC-09) ──
        SeedTx(1, R1, SvcCash, -1_000_000m, 18, null, room: Room101, folio: S1, nature: 1, kind: 0, cash: true, shift: 5);
        var p2 = SeedTx(1, R2, SvcCash, -500_000m, 19, null, room: Room102, folio: S2, nature: 1, kind: 1, cash: true, shift: 6, page: 100);
        SeedTx(1, R2, SvcCash, 500_000m, 19, null, room: Room102, folio: S2, nature: 1, kind: 1, cash: true, shift: 7, page: 100, referentType: 1, referentId: p2);
        SeedTx(1, R2, SvcTransfer, -300_000m, 20, null, nature: 1, kind: 0, paymentRef: "FT123");
        SeedTx(1, R2, SvcCash, 100_000m, 21, null, room: Room102, folio: S2, nature: 1, kind: 2, cash: true, shift: 7);
        SeedTx(1, R1, SvcDebt, -400_000m, 20, null, room: Room101, folio: S1, nature: 1, kind: 3);
        var p7 = SeedTx(1, R1, SvcCash, -200_000m, 19, null, room: Room101, folio: S1, nature: 1, kind: 0, cash: true, shift: 5, page: 100);
        SeedTx(1, R1, SvcCash, 200_000m, 19, null, room: Room101, folio: S1, nature: 1, kind: 0, cash: true, shift: 8, page: 100, referentType: 1, referentId: p7, realCash: false);

        SeedTx(2, ROther, svc2, 999_999m, 20, "ROOM_DAY", room: room201, use: sOther);
    }

    public RoomServiceRig Base { get; }
    public int TypeA { get; }
    public int TypeB { get; }
    public int TypeOther { get; }
    public int TypeRevenueOther { get; }
    public int Room101 { get; }
    public int Room102 { get; }
    public int Room103 { get; }
    public int GroupLe { get; }
    public int GroupCty { get; }
    public int PartnerKl { get; }
    public int PartnerAbc { get; }
    public int PartnerOther { get; }
    public int ClassGold { get; }
    public int ClassSilver { get; }
    public int SvcRoom { get; }
    public int SvcEal { get; }
    public int SvcFee { get; }
    public int SvcMinibar { get; }
    public int SvcDiscount { get; }
    public int SvcCash { get; }
    public int SvcTransfer { get; }
    public int SvcDebt { get; }
    public int R1 { get; }
    public int R2 { get; }
    public int R3 { get; }
    public int R4 { get; }
    public int ROther { get; }
    public int S1 { get; }
    public int S2 { get; }
    public int S3 { get; }
    public int S4 { get; }
    public int S5 { get; }
    public int S6 { get; }
    public int S7 { get; }
    public int S9 { get; }
    public int T1 { get; }
    public int T2 { get; }

    /// <summary>Tham số mỗi lần gọi VW-09 (kiểm cột xin + HotelId).</summary>
    public List<CustomerDirectoryQuery> DirectoryQueries { get; } = [];

    /// <summary>Cỡ lô mỗi lần gọi VW-22.</summary>
    public List<int> BillCalls { get; } = [];

    /// <summary>Số lần VW-22 trả số LỆCH giả (kiểm chạy lại một lần — R-15-19-22).</summary>
    public int SkewBalances { get; set; }

    /// <summary>Hồ sơ khách giả của VW-09: mã ⇒ cột.</summary>
    public Dictionary<int, Dictionary<string, object?>> Customers { get; } = new()
    {
        [C1] = new() { ["FullName"] = "Nguyễn Văn A", ["NationalityId"] = NatVn, ["GuestClassId"] = null, ["IsAnonymized"] = false },
        [C2] = new() { ["FullName"] = "John Smith", ["NationalityId"] = NatUs, ["GuestClassId"] = null, ["IsAnonymized"] = false },
        [C3] = new() { ["FullName"] = "Ẩn danh", ["NationalityId"] = NatVn, ["GuestClassId"] = null, ["IsAnonymized"] = true },
        [C4] = new() { ["FullName"] = "Pierre Dupont", ["NationalityId"] = NatFr, ["GuestClassId"] = null, ["IsAnonymized"] = false },
        [C5] = new() { ["FullName"] = "Jane Doe", ["NationalityId"] = NatUs, ["GuestClassId"] = null, ["IsAnonymized"] = false },
    };

    /// <summary>Hàm làm gì: dựng MỘT request (một DbContext, một ngữ cảnh khách sạn) với dịch vụ THẬT. Tham số: đơn vị của vai trò; log lỗi (tuỳ chọn). Tác dụng phụ: không.</summary>
    public GuestReportRequest Request(int departmentId = Dept1, bool failLog = false)
    {
        Customers[C1]["GuestClassId"] = ClassGold;
        Customers[C5]["GuestClassId"] = ClassSilver;
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Base.Users, Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;
        var user = new FakeCurrentUserService(departmentId) { UserId = RoomServiceRig.ActorId };
        var journal = new List<string>();
        var exported = new List<object>();
        var log = new Mock<ILogService>();
        var real = new LogService(new LogRepository(db, _cache), user);
        log.Setup(x => x.AddLogAsync(It.IsAny<string>(), It.IsAny<long>(), It.IsAny<string>(), It.IsAny<LogType>(), It.IsAny<bool>()))
            .Returns((string o, long id, string a, LogType t, bool s) => { journal.Add("log:" + a); return failLog ? throw new InvalidOperationException("log down") : real.AddLogAsync(o, id, a, t, s); });
        var export = new Mock<IExportService>();
        export.Setup(x => x.ExportRowsAsync(It.IsAny<IReadOnlyList<It.IsAnyType>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(new InvocationAction(inv => { journal.Add("export:" + inv.Arguments[1]); exported.AddRange(((System.Collections.IEnumerable)inv.Arguments[0]!).Cast<object>()); }))
            .ReturnsAsync(APIResponseWith<ExportFileDto>.StatusOk(new ExportFileDto { FileName = "x.xlsx", Content = [1] }));

        var timeView = new TimeSystemView(new TimeSystemRepository(db, _cache, hotel), hotel);
        var transactions = new TransactionRepository(db, _cache, hotel);
        var reservations = new ReservationRepository(db, _cache, hotel);
        var reservationRooms = new ReservationRoomRepository(db, _cache, hotel);
        var realBalance = new FolioBalanceView(transactions, reservations, reservationRooms, new ReservationRoomPriceRepository(db, _cache, hotel), new FolioSettingRepository(db, _cache, hotel), timeView);
        var balances = new Mock<IFolioBalanceView>();
        balances.Setup(x => x.GetBillsAsync(It.IsAny<FolioBillQuery>(), It.IsAny<CancellationToken>()))
            .Returns(async (FolioBillQuery q, CancellationToken c) =>
            {
                BillCalls.Add(q.ReservationIds.Count);
                var result = await realBalance.GetBillsAsync(q, c);
                if (SkewBalances <= 0 || result.Items.Count == 0)
                    return result;
                SkewBalances--;
                return result with { Items = result.Items.Select((b, i) => i == 0 ? b with { Balance = b.Balance + 1 } : b).ToList() };
            });
        var customers = new Mock<ICustomerDirectory>();
        customers.Setup(x => x.GetByIdsAsync(It.IsAny<CustomerDirectoryQuery>(), It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CustomerDirectoryQuery q, IReadOnlyCollection<int> ids, CancellationToken _) =>
            {
                DirectoryQueries.Add(q);
                if (ids.Count is 0 or > 100)
                    return APIResponseWith<List<CustomerDirectoryRowDTO>>.WithMessage(false, "Mỗi lệnh từ 1 đến 100 khách");
                return APIResponseWith<List<CustomerDirectoryRowDTO>>.StatusOk(ids.Where(id => Customers.ContainsKey(id) && q.HotelId == 1)
                    .Select(id => new CustomerDirectoryRowDTO { Id = id, HotelId = 1, Columns = q.Columns.ToDictionary(c => c, c => Customers[id].GetValueOrDefault(c)) }).ToList());
            });
        var nationalities = new Mock<INationalityRepository>();
        var allNationalities = new List<Nationality>
        {
            new() { Id = NatVn, Code = "VN", Name = "Việt Nam", IsMainCurrency = true }, new() { Id = NatUs, Code = "US", Name = "Mỹ" }, new() { Id = NatFr, Code = "FR", Name = "Pháp", Status = false },
        };
        nationalities.Setup(x => x.GetAllAsync(It.IsAny<Expression<Func<Nationality, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .ReturnsAsync((Expression<Func<Nationality, bool>> p, CancellationToken _, bool _) => allNationalities.Where(p.Compile()).ToList());

        var logger = new ListLogger<GuestReportService>();
        var service = new GuestReportService(
            logger, reservations, reservationRooms, new ReservationRoomCustomerRepository(db, _cache, hotel), transactions, new TransactionItemRepository(db, _cache, hotel),
            new GuestClassRepository(db, _cache, hotel), nationalities.Object, new RoomTypeRepository(db, _cache, hotel), new RoomRepository(db, _cache, hotel), new ServiceRepository(db, _cache, hotel),
            new ServiceTypeRepository(db, _cache, hotel), new HotelServiceBindingRepository(db, _cache, hotel), new PartnerRepository(db, _cache, hotel), new PartnerGroupRepository(db, _cache, hotel),
            new PartnerReceiptRepository(db, _cache, hotel), new PartnerReceiptAllocationRepository(db, _cache, hotel), new HotelRepository(db, _cache), hotel, timeView, customers.Object, balances.Object,
            new FolioReceivableView(transactions, reservations, Mock.Of<IFolioRowLock>()), log.Object, export.Object, user, new NoOpUserMappingService());
        return new GuestReportRequest(service, export, log, logger, journal, exported);
    }

    /// <summary>Số dòng nhật ký lõi (adm.Log) đã ghi.</summary>
    public long Logs() => Base.Count("SELECT COUNT(*) FROM \"Log\"");

    public static string Text(DateTime value) => value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    private static DateTime At(int day, int hour) => new(2026, 11, day, hour, 0, 0);

    private static string Dec(decimal value) => value.ToString("0.0###", CultureInfo.InvariantCulture);

    private int SeedServiceType(int hotelId, string code, string name, int nature)
        => Base.SeedRaw("ServiceType", ("HotelId", hotelId), ("Code", code), ("Name", name), ("Nature", nature), ("RequireRoom", 0), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));

    private int SeedService(int hotelId, int typeId, string code, string name, bool cash = false, bool billItems = false)
        => Base.SeedRaw("Service", ("HotelId", hotelId), ("ServiceTypeId", typeId), ("Code", code), ("Name", name), ("Price", "0.0"), ("TaxRate", "0.0"), ("ServiceCharge", "0.0"), ("IsNET", 1),
            ("BillType", billItems ? 1 : 0), ("IsAllowEditPrice", 1), ("IsDiscountTrans", 0), ("IsCash", cash ? 1 : 0), ("RequirePaymentRef", 0), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));

    private int SeedReservation(int hotelId, string reference, int groupId, int partnerId, int status, DateTime created, bool hold = false)
        => Base.SeedRaw("Reservation", ("HotelId", hotelId), ("BookingReference", reference), ("Status", status), ("PartnerId", partnerId), ("PartnerGroupId", groupId),
            ("OrdererFullName", "Người đặt " + reference), ("RentalType", 0), ("IsHold", hold ? 1 : 0), ("CreatedDate", Text(created)), ("CreatedUser", 0));

    private int SeedStay(int hotelId, int reservationId, int typeId, int status, DateTime checkIn, DateTime checkOut, int? roomId, int rental = 0)
        => Base.SeedRaw("ReservationRoom", ("ReservationId", reservationId), ("HotelId", hotelId), ("RoomTypeId", typeId), ("RoomId", roomId), ("Status", status), ("RentalType", rental),
            ("CheckInTime", Text(checkIn)), ("CheckOutTime", Text(checkOut)), ("Adults", 2), ("IsDefaultPrice", 1), ("Price", "0.0"), ("CreatedDate", Stamp), ("CreatedUser", 0));

    private void SeedGuest(int hotelId, int stayId, int customerId, DateTime checkIn, DateTime? checkOut)
        => Base.SeedRaw("ReservationRoomCustomer", ("ReservationRoomId", stayId), ("HotelId", hotelId), ("CustomerId", customerId), ("CheckInTime", Text(checkIn)),
            ("CheckOutTime", checkOut is { } o ? Text(o) : null), ("NoIdDocument", 0), ("CreatedDate", Stamp), ("CreatedUser", 0));

    private int SeedTx(int hotelId, int reservationId, int serviceId, decimal total, int day, string? binding, int? room = null, int? use = null, int? folio = null, int page = 1,
        int? referentType = null, int? referentId = null, bool discount = false, decimal? firstTax = null, decimal tax = 0m, int nature = 0, int? kind = null, bool cash = false, int? shift = null,
        bool billItems = false, string? note = null, string? paymentRef = null, bool realCash = true)
        => Base.SeedRaw("Transaction", ("HotelId", hotelId), ("ReservationId", reservationId), ("UseReservationRoomId", use), ("FolioReservationRoomId", folio), ("RoomId", room), ("ServiceId", serviceId),
            ("ServiceName", "DV " + serviceId), ("BindingCode", binding), ("IsDiscountTrans", discount ? 1 : 0), ("Nature", nature), ("PaymentKind", kind), ("IsCash", cash ? 1 : 0), ("BillType", billItems ? 1 : 0),
            ("Page", page), ("Price", Dec(total)), ("Quantity", "1.0"), ("TaxRate", "0.0"), ("ServiceRate", "0.0"), ("TotalDiscount", "0.0"), ("TotalFirstTax", Dec(firstTax ?? total)), ("TotalService", "0.0"),
            ("TotalTax", Dec(tax)), ("Total", Dec(total)), ("IsNET", 0), ("ReferentType", referentType), ("ReferentId", referentId), ("DateSystem", Text(At(day, 0))), ("ShiftId", shift), ("PaymentRef", paymentRef),
            ("PostMode", 0), ("HasRealCash", realCash ? 1 : 0), ("Note", note), ("CreatedDate", Text(At(day, 10))), ("CreatedUser", 0));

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
