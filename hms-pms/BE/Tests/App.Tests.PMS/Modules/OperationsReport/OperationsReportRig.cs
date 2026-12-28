using System.Globalization;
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
using PTCore.Persistence.Base;
using HotelEntity = App.Modules.PMS.Domain.Hotel;

namespace App.Tests.PMS.Modules.OperationsReport;

/// <summary>
/// Giàn test HÀNH VI của Báo cáo vận hành (#47 — A-128 mục 5): SQLite in-memory với model EF THẬT (<see cref="RoomServiceRig"/>), dịch vụ THẬT trên repository CÓ PHẠM VI + VW-01 / VW-02 / VW-20 / VW-22 thật;
/// VW-06 (số dư theo đơn), VW-09 (họ tên), VW-15 (khai báo quá hạn) và xuất Excel là giả lập. BỘ DỮ LIỆU GIEO (D = 21/11/2026, thứ Bảy) — số kỳ vọng tính tay ở các tệp test:
/// <list type="bullet">
/// <item>Khách sạn 1: loại A (phòng 101, 102 — Buồng phòng «Bẩn»), loại B (phòng 103). Đóng ngày: 19/11 Close KHÔNG số chốt · 20/11 Close CÓ số chốt (A = 3, B = 1).</item>
/// <item>Đơn: R1 Checkin (S1 A/101 19→22, khách An + Bình) · R2 Checkin (S2 B/103 20→21, khách Cường) · R3 Booked (S3 A/101 21→23 dự kiến 2 · S4 A chưa xếp 22→24 · S9 A/102 21→23) ·
/// R4 Checkout (S5 A/102 18→21, trả 21 lúc 10:00, khách Dũng) · R5 (S6 NoShow, S7 Cancel — đến 21) · R6 Checkin (S8 B chưa xếp 21→22, khách Em) · R7 Booked chỉ bill dương.</item>
/// <item>Bill (VW-22 thật): R1 — S1 trang 1 dư nợ 700.000, S1 trang 2 cọc −200.000, sổ quỹ chung 50.000, cặp huỷ trang 100 · R2 bằng 0 · R3 — S3 cọc −1.000.000, S9 dư nợ 100.000 · R7 dư nợ 80.000.</item>
/// <item>Doanh thu 20/11: ROOM_DAY 900.000 (+ cặp huỷ), EAL_OUT 100.000, ROOM_HOUR 200.000, minibar 50.000 (lệch 1 đồng), giặt là 120.000, CANCEL_FEE 70.000 · 19/11: ROOM_DAY 500.000.</item>
/// <item>City Ledger (VW-20 thật): R4 đối tác ABC — Receivable −600.000 (01/09), −400.000 (11/11); phiếu thu 300.000 (15/11) phân bổ 250.000 vào giao dịch 01/09.</item>
/// <item>Kho: BIA (theo dõi, min 10), NUOC (theo dõi, max 50), OLD (tắt theo dõi, còn tồn), NONE (tắt, không dòng); hai kho; một phiếu kiểm kê (lập 7, duyệt 8, đơn giá 20.000).</item>
/// <item>Kiểm soát nội bộ tháng 10: ROOM_DAY 1.000.000, đền bù −150.000 (người 7), điều chỉnh +80.000 ROOM_DAY PostMode 1 (người 8), Edit −50.000 ROOM_DAY (người 7), Edit + Adjustment −20.000 (người 8), đền bù đã huỷ (trang 100).</item>
/// <item>Khách sạn 2: đơn Checkin + ROOM_DAY 999.999, kho riêng — KHÔNG được lọt vào báo cáo của khách sạn 1 (IDOR, A-10).</item>
/// </list>
/// </summary>
public sealed class OperationsReportRig : IDisposable
{
    public const int Dept1 = RoomServiceRig.Dept1;
    public const int Dept2 = RoomServiceRig.Dept2;
    public static readonly DateTime Today = new(2026, 11, 21);
    public static readonly DateTime Yesterday = Today.AddDays(-1);
    /// <summary>Ngày đóng đầu tiên của khách sạn 1.</summary>
    public static readonly DateTime FirstClose = new(2026, 10, 1);
    private const string Stamp = "2026-01-01 00:00:00";

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    public OperationsReportRig()
    {
        Base = new RoomServiceRig();
        Base.Connection.CreateCollation(AccentInsensitiveFilter.Collation, (a, b) => string.Compare(a, b, StringComparison.OrdinalIgnoreCase));   // SQLite không có collation SQL Server (GetPartners — review #47 minor 8)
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
        Base.SeedRoom(2, zone2, floor2, type2, "201");

        var group = Base.SeedRaw("PartnerGroup", ("HotelId", 1), ("Code", "CTY"), ("Name", "Công ty"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        var groupLe = Base.SeedRaw("PartnerGroup", ("HotelId", 1), ("Code", "LE"), ("Name", "Khách lẻ"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        var group2 = Base.SeedRaw("PartnerGroup", ("HotelId", 2), ("Code", "LE"), ("Name", "Khách lẻ 2"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        PartnerLe = Base.SeedRaw("Partner", ("HotelId", 1), ("PartnerGroupId", groupLe), ("Code", "KL"), ("Name", "Khách lẻ"), ("IsDefault", 1), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        PartnerCty = Base.SeedRaw("Partner", ("HotelId", 1), ("PartnerGroupId", group), ("Code", "ABC"), ("Name", "Công ty ABC"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        PartnerOther = Base.SeedRaw("Partner", ("HotelId", 2), ("PartnerGroupId", group2), ("Code", "KL"), ("Name", "Khách lẻ 2"), ("IsDefault", 1), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));

        var typeRoom = SeedServiceType(1, "TP", "Tiền phòng", 0);
        var typeOther = SeedServiceType(1, "DV", "Dịch vụ", 0);
        var typePay = SeedServiceType(1, "TT", "Thanh toán", 1);
        SvcRoom = SeedService(1, typeRoom, "TIENPHONG", "Tiền phòng");
        var svcEal = SeedService(1, typeRoom, "PHUPHI", "Phụ phí");
        var svcHour = SeedService(1, typeRoom, "THUEGIO", "Thuê giờ");
        SvcMinibar = SeedService(1, typeOther, "NUOC", "Nước suối");
        SvcLaundry = SeedService(1, typeOther, "GIATLA", "Giặt là");
        var svcCancelFee = SeedService(1, typeOther, "PHIHUY", "Phí huỷ");
        var svcComp = SeedService(1, typeOther, "DENBU", "Đền bù");
        var svcCash = SeedService(1, typePay, "TM", "Tiền mặt");
        var svcDebt = SeedService(1, typePay, "CONGNO", "Ghi công nợ");
        var type2Room = SeedServiceType(2, "TP", "Tiền phòng 2", 0);
        var svc2 = SeedService(2, type2Room, "TIENPHONG", "Tiền phòng 2");
        Base.SeedRaw("HotelServiceBinding", ("HotelId", 1), ("BindingCode", "ROOM_DAY"), ("ServiceId", SvcRoom), ("CreatedDate", Stamp), ("CreatedUser", 0));

        // Đơn + phòng-đơn (VW-04 / VW-03)
        R1 = SeedReservation(1, "BK-1", PartnerCty, 3);
        R2 = SeedReservation(1, "BK-2", PartnerLe, 3);
        R3 = SeedReservation(1, "BK-3", PartnerCty, 1);
        R4 = SeedReservation(1, "BK-4", PartnerCty, 4);
        var r5 = SeedReservation(1, "BK-5", PartnerLe, 0);
        R6 = SeedReservation(1, "BK-6", PartnerLe, 3);
        R7 = SeedReservation(1, "BK-7", PartnerLe, 1);
        var r9 = SeedReservation(2, "BK-9", PartnerOther, 3);
        S1 = SeedStay(1, R1, TypeA, 3, At(19, 14), At(22, 12), roomId: Room101);
        S2 = SeedStay(1, R2, TypeB, 3, At(20, 14), At(21, 12), roomId: Room103);
        S3 = SeedStay(1, R3, TypeA, 1, At(21, 14), At(23, 12), roomId: Room101, adults: 2);
        SeedStay(1, R3, TypeA, 1, At(22, 14), At(24, 12));
        S9 = SeedStay(1, R3, TypeA, 1, At(21, 15), At(23, 12), roomId: Room102);
        S5 = SeedStay(1, R4, TypeA, 4, At(18, 14), At(21, 12), roomId: Room102, statusDate: Today, actualOut: At(21, 10));
        SeedStay(1, r5, TypeB, 0, At(21, 14), At(22, 12));
        SeedStay(1, r5, TypeB, 2, At(21, 16), At(22, 12));
        S8 = SeedStay(1, R6, TypeB, 3, At(21, 9), At(22, 12));
        var s99 = SeedStay(2, r9, type2, 3, At(20, 14), At(23, 12));
        SeedGuest(1, S1, CustomerAn, At(19, 14));
        SeedGuest(1, S1, CustomerBinh, At(19, 15));
        SeedGuest(1, S2, CustomerCuong, At(20, 14));
        SeedGuest(1, S5, CustomerDung, At(18, 14));
        SeedGuest(1, S8, CustomerEm, At(21, 9));

        // Nhật ký đóng ngày (VW-14); dòng đầu: khách sạn đã hoạt động từ tháng trước nên lũy kế tháng 11 tính từ ngày 1 (R-15-10-48)
        SeedLog(1, FirstClose, 0);
        SeedLog(1, Yesterday.AddDays(-1), 0);
        var close20 = SeedLog(1, Yesterday, 0);
        Base.SeedRaw("NightAuditAvailability", ("NightAuditLogId", close20), ("RoomTypeId", TypeA), ("AvailableRooms", 3));
        Base.SeedRaw("NightAuditAvailability", ("NightAuditLogId", close20), ("RoomTypeId", TypeB), ("AvailableRooms", 1));

        // Giao dịch (VW-05 / VW-22)
        SeedTx(1, R1, SvcRoom, 500_000m, Yesterday.AddDays(-1), "ROOM_DAY", folio: S1);
        SeedTx(1, R1, SvcRoom, 500_000m, Yesterday, "ROOM_DAY", folio: S1);
        SeedTx(1, R1, svcCash, -300_000m, Yesterday, null, folio: S1, nature: 1, paymentKind: 0);
        SeedTx(1, R1, svcCash, -200_000m, Yesterday, null, folio: S1, page: 2, nature: 1, paymentKind: 1);
        SeedTx(1, R1, SvcMinibar, 50_000m, Yesterday, null, firstTax: 45_000m, tax: 4_999m);
        var cancelled = SeedTx(1, R1, SvcRoom, 500_000m, Yesterday, "ROOM_DAY", folio: S1, page: 100);
        SeedTx(1, R1, SvcRoom, -500_000m, Yesterday, "ROOM_DAY", folio: S1, page: 100, referentType: 1, referentId: cancelled);
        SeedTx(1, R2, SvcRoom, 400_000m, Yesterday, "ROOM_DAY", folio: S2);
        SeedTx(1, R2, svcCash, -400_000m, Yesterday, null, folio: S2, nature: 1, paymentKind: 0);
        SeedTx(1, R4, svcEal, 100_000m, Yesterday, "EAL_OUT", folio: S5);
        SeedTx(1, R4, svcHour, 200_000m, Yesterday, "ROOM_HOUR", folio: S5);
        SeedTx(1, R4, SvcLaundry, 120_000m, Yesterday, null, folio: S5);
        SeedTx(1, R7, svcCancelFee, 70_000m, Yesterday, "CANCEL_FEE");
        SeedTx(1, R7, SvcLaundry, 10_000m, Yesterday.AddDays(-30), null);
        SeedTx(1, R3, svcCash, -1_000_000m, Yesterday.AddDays(-5), null, folio: S3, nature: 1, paymentKind: 1);
        SeedTx(1, R3, SvcMinibar, 100_000m, Yesterday.AddDays(-5), null, folio: S9);
        Receivable1 = SeedTx(1, R4, svcDebt, -600_000m, new DateTime(2026, 9, 1), null, nature: 1, paymentKind: 3);
        SeedTx(1, R4, svcDebt, -400_000m, new DateTime(2026, 11, 11), null, nature: 1, paymentKind: 3);
        var receipt = Base.SeedRaw("PartnerReceipt", ("HotelId", 1), ("PartnerId", PartnerCty), ("ServiceId", svcCash), ("Kind", 0), ("Amount", "300000.0"),
            ("DateSystem", Text(new DateTime(2026, 11, 15))), ("CreatedDate", Stamp), ("CreatedUser", 0));
        Base.SeedRaw("PartnerReceiptAllocation", ("HotelId", 1), ("PartnerReceiptId", receipt), ("TransactionId", Receivable1), ("Amount", "250000.0"), ("CreatedDate", Stamp), ("CreatedUser", 0));
        SeedTx(2, r9, svc2, 999_999m, Yesterday, "ROOM_DAY", folio: s99);

        // Kiểm soát nội bộ (tháng 10)
        SeedTx(1, R4, SvcRoom, 1_000_000m, new DateTime(2026, 10, 10), "ROOM_DAY");
        SeedTx(1, R4, svcComp, -150_000m, new DateTime(2026, 10, 15), "COMPENSATION", firstTax: -136_364m, user: 7);
        SeedTx(1, R4, SvcRoom, 80_000m, new DateTime(2026, 10, 16), "ROOM_DAY", postMode: 1, user: 8);
        SeedTx(1, R4, SvcRoom, -50_000m, new DateTime(2026, 10, 17), "ROOM_DAY", referentType: 2, referentId: 1, postMode: 0, user: 7);
        SeedTx(1, R4, SvcMinibar, -20_000m, new DateTime(2026, 10, 18), null, referentType: 2, referentId: 1, postMode: 1, user: 8);
        var comp = SeedTx(1, R4, svcComp, -90_000m, new DateTime(2026, 10, 19), "COMPENSATION", page: 100, user: 7);
        SeedTx(1, R4, svcComp, 90_000m, new DateTime(2026, 10, 19), "COMPENSATION", page: 100, referentType: 1, referentId: comp, user: 7);

        // Kho (VW-13)
        var unit = Base.SeedRaw("Unit", ("HotelId", 1), ("Code", "CHAI"), ("Name", "Chai"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        Warehouse1 = Base.SeedRaw("Warehouse", ("HotelId", 1), ("Code", "KHO1"), ("Name", "Kho chính"), ("IsActive", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        Warehouse2 = Base.SeedRaw("Warehouse", ("HotelId", 1), ("Code", "KHO2"), ("Name", "Kho quầy"), ("IsActive", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        WarehouseOther = Base.SeedRaw("Warehouse", ("HotelId", 2), ("Code", "KHO1"), ("Name", "Kho 2"), ("IsActive", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        ProductBia = SeedProduct(1, "BIA", "Bia lon", unit, true, min: 10m);
        ProductNuoc = SeedProduct(1, "NUOC", "Nước suối", unit, true, max: 50m);
        ProductOld = SeedProduct(1, "OLD", "Hàng cũ", unit, false);
        SeedProduct(1, "NONE", "Không dùng", unit, false);
        var product2 = SeedProduct(2, "BIA", "Bia 2", 0, true);
        SeedMovement(1, ProductBia, Warehouse1, 0, 100m, new DateTime(2026, 10, 25));
        SeedMovement(1, ProductBia, Warehouse1, 1, 30m, new DateTime(2026, 11, 5));
        var adjust = SeedMovement(1, ProductBia, Warehouse1, 2, -5m, new DateTime(2026, 11, 10));
        SeedMovement(1, ProductBia, Warehouse2, 0, 20m, new DateTime(2026, 11, 12));
        SeedMovement(1, ProductNuoc, Warehouse1, 0, 60m, new DateTime(2026, 11, 3));
        var sale = SeedTx(1, R1, SvcMinibar, 0m, new DateTime(2026, 11, 20), null);
        SaleTransaction = sale;
        var item = Base.SeedRaw("TransactionItem", ("HotelId", 1), ("TransactionId", sale), ("ProductId", ProductNuoc), ("ProductName", "Nước suối"), ("WarehouseId", Warehouse1),
            ("Quantity", "2.0"), ("Price", "0.0"), ("Total", "0.0"), ("CreatedDate", Stamp), ("CreatedUser", 0));
        SeedMovement(1, ProductNuoc, Warehouse1, 1, 2m, new DateTime(2026, 11, 20), item);
        SeedMovement(1, ProductNuoc, Warehouse2, 2, 3m, new DateTime(2026, 11, 18));
        SeedMovement(1, ProductOld, Warehouse1, 0, 5m, new DateTime(2026, 10, 1));
        SeedMovement(2, product2, WarehouseOther, 0, 777m, new DateTime(2026, 11, 2));
        var count = Base.SeedRaw("StockCount", ("HotelId", 1), ("WarehouseId", Warehouse1), ("Status", 2), ("CountDate", Text(new DateTime(2026, 11, 10))), ("Reason", "Kiểm cuối kỳ"),
            ("ResolvedUser", 8), ("CreatedDate", Stamp), ("CreatedUser", 7));
        Base.SeedRaw("StockCountLine", ("StockCountId", count), ("HotelId", 1), ("ProductId", ProductBia), ("ExpectedStock", "70.0"), ("CountedQuantity", "65.0"), ("UnitPrice", "20000.0"),
            ("Result", 1), ("StockMovementId", adjust), ("CreatedDate", Stamp), ("CreatedUser", 7));
    }

    public RoomServiceRig Base { get; }
    public int TypeA { get; }
    public int TypeB { get; }
    public int TypeOther { get; }
    public int Room101 { get; }
    public int Room102 { get; }
    public int Room103 { get; }
    public int PartnerLe { get; }
    public int PartnerCty { get; }
    public int PartnerOther { get; }
    public int SvcRoom { get; }
    public int SvcMinibar { get; }
    public int SvcLaundry { get; }
    public int R1 { get; }
    public int R2 { get; }
    public int R3 { get; }
    public int R4 { get; }
    public int R6 { get; }
    public int R7 { get; }
    public int S1 { get; }
    public int S2 { get; }
    public int S3 { get; }
    public int S5 { get; }
    public int S8 { get; }
    public int S9 { get; }
    public int Receivable1 { get; }
    public int SaleTransaction { get; }
    public int Warehouse1 { get; }
    public int Warehouse2 { get; }
    public int WarehouseOther { get; }
    public int ProductBia { get; }
    public int ProductNuoc { get; }
    public int ProductOld { get; }

    public const int CustomerAn = 501;
    public const int CustomerBinh = 502;
    public const int CustomerCuong = 503;
    public const int CustomerDung = 504;
    public const int CustomerEm = 505;

    /// <summary>Họ tên khách giả lập của VW-09 (khách sạn 1).</summary>
    public static readonly IReadOnlyDictionary<int, string> CustomerNames = new Dictionary<int, string>
    {
        [CustomerAn] = "Nguyễn Văn An", [CustomerBinh] = "Trần Thị Bình", [CustomerCuong] = "Lê Văn Cường", [CustomerDung] = "Phạm Dũng", [CustomerEm] = "Đỗ Em",
    };

    /// <summary>Hàm làm gì: dựng MỘT request (một DbContext, một ngữ cảnh khách sạn) với dịch vụ THẬT. Tham số: đơn vị của vai trò; log lỗi (tuỳ chọn). Tác dụng phụ: không.</summary>
    public OperationsReportRequest Request(int departmentId = Dept1, bool failLog = false)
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

        var timeView = new TimeSystemView(new TimeSystemRepository(db, _cache, hotel), hotel);
        var transactions = new TransactionRepository(db, _cache, hotel);
        var reservations = new ReservationRepository(db, _cache, hotel);
        var reservationRooms = new ReservationRoomRepository(db, _cache, hotel);
        var rooms = new RoomRepository(db, _cache, hotel);
        var roomTypes = new RoomTypeRepository(db, _cache, hotel);
        var availability = new ReservationAvailability(rooms, roomTypes, new ZoneRepository(db, _cache, hotel), new RoomBlockRepository(db, _cache, hotel), reservationRooms, timeView);
        var realBalance = new FolioBalanceView(transactions, reservations, reservationRooms, new ReservationRoomPriceRepository(db, _cache, hotel), new FolioSettingRepository(db, _cache, hotel), timeView);
        var balances = new Mock<IFolioBalanceView>();
        balances.Setup(x => x.GetBillsAsync(It.IsAny<FolioBillQuery>(), It.IsAny<CancellationToken>()))
            .Returns((FolioBillQuery q, CancellationToken c) => { BillCalls.Add(q.ReservationIds.Count); return realBalance.GetBillsAsync(q, c); });
        balances.Setup(x => x.GetOrderBalanceAsync(It.IsAny<int>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, DateTime? _, CancellationToken _) => new FolioOrderBalance(id, 0m, id == R2 ? [new FolioFolioBalance(S2, 150_000m, false)] : [], false, 0m, false));
        var customers = new Mock<ICustomerDirectory>();
        customers.Setup(x => x.GetByIdsAsync(It.IsAny<CustomerDirectoryQuery>(), It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CustomerDirectoryQuery q, IReadOnlyCollection<int> ids, CancellationToken _) =>
            {
                DirectoryQueries.Add(q);
                return APIResponseWith<List<CustomerDirectoryRowDTO>>.StatusOk(ids.Where(CustomerNames.ContainsKey)
                    .Select(id => new CustomerDirectoryRowDTO { Id = id, HotelId = 1, Columns = new Dictionary<string, object?> { ["FullName"] = CustomerNames[id] } }).ToList());
            });
        var declarations = new Mock<IDeclarationService>();
        declarations.Setup(x => x.GetOverdueCountsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(APIResponseWith<DeclarationOverdueCountsDTO>.StatusOk(new DeclarationOverdueCountsDTO { OverdueVietnam = 2, OverdueForeign = 1, OverdueNoGuest = 1, Undetermined = 9 }));

        // VW-02 THẬT, chỉ ghi lại khoảng [from, to) mỗi lần gọi (R-15-10-18: khoảng đọc không được tỉ lệ theo D − Ngày xem).
        var nightly = new Mock<IReservationAvailability>(MockBehavior.Strict);
        nightly.Setup(x => x.GetNightlyAsync(It.IsAny<int?>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .Returns((int? type, DateTime from, DateTime to, CancellationToken c) => { NightlyCalls.Add((from, to)); return availability.GetNightlyAsync(type, from, to, c); });
        var logger = new ListLogger<OperationsReportService>();
        var service = new OperationsReportService(
            logger, reservations, reservationRooms, new ReservationRoomCustomerRepository(db, _cache, hotel), transactions, new TransactionItemRepository(db, _cache, hotel),
            new NightAuditLogRepository(db, _cache, hotel), new NightAuditAvailabilityRepository(db, _cache), roomTypes, rooms, new ServiceRepository(db, _cache, hotel),
            new HotelServiceBindingRepository(db, _cache, hotel), new PartnerRepository(db, _cache, hotel), new PartnerGroupRepository(db, _cache, hotel),
            new PartnerReceiptRepository(db, _cache, hotel), new PartnerReceiptAllocationRepository(db, _cache, hotel),
            new FolioReceivableView(transactions, reservations, Mock.Of<IFolioRowLock>()), new ProductRepository(db, _cache, hotel), new UnitRepository(db, _cache, hotel),
            new WarehouseRepository(db, _cache, hotel), new StockMovementRepository(db, _cache, hotel), new StockCountRepository(db, _cache, hotel), new StockCountLineRepository(db, _cache, hotel),
            new HotelRepository(db, _cache), hotel, timeView, nightly.Object, balances.Object, customers.Object, declarations.Object, log.Object, export.Object, user, new NoOpUserMappingService());
        _parts = (hotel, timeView, reservations, reservationRooms);
        return new OperationsReportRequest(service, export, log, logger, journal);
    }

    private (HotelContext Hotel, TimeSystemView Time, ReservationRepository Reservations, ReservationRoomRepository Rooms) _parts;

    /// <summary>
    /// Hàm làm gì: dựng một request của GetOverview — ngữ cảnh khách sạn, ngày hệ thống, repository và dịch vụ Báo cáo vận hành (tồn kho) THẬT; nguồn của module khác là giả lập do test khai.
    /// </summary>
    public OperationsReportOverviewService Overview(OperationsReportOverviewSources sources, int departmentId = Dept1, IOperationsReportService? reports = null)
    {
        var request = Request(departmentId);
        var (hotel, time, reservations, rooms) = _parts;
        return new OperationsReportOverviewService(sources.Log, hotel, time, reservations, rooms, reports ?? request.Service,
            sources.RoomPlan.Object, sources.NightAudit.Object, sources.Shift.Object, sources.Reservation.Object, sources.Complaint.Object);
    }

    /// <summary>Khoảng [from, to) của mỗi lần gọi VW-02 (GetNightlyAsync).</summary>
    public List<(DateTime From, DateTime To)> NightlyCalls { get; } = [];

    /// <summary>Cỡ lô mỗi lần gọi VW-22 (kiểm «không gọi lô rỗng, không quá 100 mã»).</summary>
    public List<int> BillCalls { get; } = [];

    /// <summary>Tham số mỗi lần gọi VW-09 (kiểm chỉ xin cột FullName với người đọc Mod15).</summary>
    public List<CustomerDirectoryQuery> DirectoryQueries { get; } = [];

    /// <summary>Số dòng nhật ký lõi (adm.Log) đã ghi.</summary>
    public long Logs() => Base.Count("SELECT COUNT(*) FROM \"Log\"");

    /// <summary>Hàm làm gì: nhân bản MỘT dòng <paramref name="count"/> lần bằng SQL (cột ghi đè là biểu thức SQL theo biến <c>i</c>) — dựng nhanh dữ liệu lớn cho test trần. Tác dụng phụ: ghi CSDL.</summary>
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

    private static DateTime At(int day, int hour) => new(2026, 11, day, hour, 0, 0);

    private static string Dec(decimal value) => value.ToString("0.0###", CultureInfo.InvariantCulture);

    private int SeedServiceType(int hotelId, string code, string name, int nature)
        => Base.SeedRaw("ServiceType", ("HotelId", hotelId), ("Code", code), ("Name", name), ("Nature", nature), ("RequireRoom", 0), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));

    private int SeedService(int hotelId, int typeId, string code, string name)
        => Base.SeedRaw("Service", ("HotelId", hotelId), ("ServiceTypeId", typeId), ("Code", code), ("Name", name), ("Price", "0.0"), ("TaxRate", "0.0"), ("ServiceCharge", "0.0"), ("IsNET", 1), ("BillType", 0),
            ("IsAllowEditPrice", 1), ("IsDiscountTrans", 0), ("IsCash", 0), ("RequirePaymentRef", 0), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));

    private int SeedReservation(int hotelId, string reference, int partnerId, int status)
        => Base.SeedRaw("Reservation", ("HotelId", hotelId), ("BookingReference", reference), ("Status", status), ("PartnerId", partnerId), ("PartnerGroupId", 0),
            ("OrdererFullName", "Người đặt " + reference), ("RentalType", 0), ("IsHold", 0), ("CreatedDate", Stamp), ("CreatedUser", 0));

    internal int SeedStay(int hotelId, int reservationId, int typeId, int status, DateTime checkIn, DateTime checkOut, int? roomId = null, DateTime? statusDate = null, DateTime? actualOut = null, int adults = 1)
        => Base.SeedRaw("ReservationRoom", ("ReservationId", reservationId), ("HotelId", hotelId), ("RoomTypeId", typeId), ("RoomId", roomId), ("Status", status), ("RentalType", 0),
            ("CheckInTime", Text(checkIn)), ("CheckOutTime", Text(checkOut)), ("ActualCheckOutTime", actualOut is { } a ? Text(a) : null), ("Adults", adults), ("IsDefaultPrice", 1), ("Price", "0.0"),
            ("StatusDateSystem", statusDate is { } d ? d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null), ("CreatedDate", Stamp), ("CreatedUser", 0));

    private int SeedGuest(int hotelId, int stayId, int customerId, DateTime checkIn)
        => Base.SeedRaw("ReservationRoomCustomer", ("HotelId", hotelId), ("ReservationRoomId", stayId), ("CustomerId", customerId), ("CheckInTime", Text(checkIn)), ("NoIdDocument", 0),
            ("CreatedDate", Stamp), ("CreatedUser", 0));

    internal int SeedLog(int hotelId, DateTime day, int action)
        => Base.SeedRaw("NightAuditLog", ("HotelId", hotelId), ("Date", Text(day)), ("Action", action), ("UserId", 3), ("CreatedDate", Text(day.AddDays(1).AddHours(1))));

    internal int SeedTx(int hotelId, int reservationId, int serviceId, decimal total, DateTime day, string? binding, int? folio = null, int page = 1, int? referentType = null, int? referentId = null,
        decimal? firstTax = null, decimal tax = 0m, int nature = 0, int? paymentKind = null, int? postMode = 0, int user = 0)
        => Base.SeedRaw("Transaction", ("HotelId", hotelId), ("ReservationId", reservationId), ("FolioReservationRoomId", folio), ("ServiceId", serviceId), ("ServiceName", "DV " + serviceId),
            ("BindingCode", binding), ("IsDiscountTrans", 0), ("Nature", nature), ("PaymentKind", paymentKind), ("IsCash", 0), ("BillType", 0), ("Page", page),
            ("Price", Dec(total)), ("Quantity", "1.0"), ("TaxRate", "0.0"), ("ServiceRate", "0.0"), ("TotalDiscount", "0.0"), ("TotalFirstTax", Dec(firstTax ?? total)), ("TotalService", "0.0"),
            ("TotalTax", Dec(tax)), ("Total", Dec(total)), ("IsNET", 0), ("ReferentType", referentType), ("ReferentId", referentId), ("DateSystem", Text(day.Date)),
            ("PostMode", postMode), ("HasRealCash", 1), ("CreatedDate", Text(day.Date.AddHours(10))), ("CreatedUser", user));

    private int SeedProduct(int hotelId, string code, string name, int unitId, bool useWarehouse, decimal? min = null, decimal? max = null)
        => Base.SeedRaw("Product", ("HotelId", hotelId), ("Code", code), ("Name", name), ("UnitId", unitId), ("Price", "0.0"), ("ImportPrice", "0.0"), ("UseWarehouse", useWarehouse ? 1 : 0),
            ("MinimumInventory", min is { } a ? Dec(a) : null), ("MaximumInventory", max is { } b ? Dec(b) : null), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));

    internal int SeedMovement(int hotelId, int productId, int warehouseId, int type, decimal quantity, DateTime date, int? referenceItemId = null, int? receiptId = null)
        => Base.SeedRaw("StockMovement", ("HotelId", hotelId), ("ProductId", productId), ("WarehouseId", warehouseId), ("Type", type), ("Quantity", Dec(quantity)), ("Date", Text(date)),
            ("ReferenceTransactionItemId", referenceItemId), ("StockReceiptId", receiptId), ("Note", type == 2 ? "điều chỉnh kiểm kê" : null), ("CreatedDate", Text(date.AddHours(9))), ("CreatedUser", 7));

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
