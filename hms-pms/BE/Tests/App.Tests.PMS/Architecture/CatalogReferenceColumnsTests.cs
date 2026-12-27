using System.Text.RegularExpressions;
using App.Modules.PMS.Application;
using App.Modules.PMS.Domain.HotelScope;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using MapsterMapper;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Persistence;
using PTCore.Application.Mapping;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Platform.Application;
using PTCore.Persistence.Base;
using PTCore.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PTCore.Persistence.Sources;

namespace App.Tests.PMS.Architecture;

/// <summary>
/// GATE (A-238, review kiến trúc K1-9): XOÁ danh mục không được để lọt tham chiếu (xoá lọt ⇒ báo cáo / màn lịch sử mất tên).
/// (1) Mọi cột trỏ về danh mục trong <c>_contracts/_architecture/sql-table/*.sql</c> — kể cả tên có tiền tố — phải có trong <c>ReferenceColumns</c> của danh mục hoặc trong danh sách bỏ qua CÓ LÝ DO;
/// (2) mỗi cặp đã khai được gieo MỘT dòng trên SQLite rồi gọi <c>Delete</c> THẬT của dịch vụ: phải bị chặn — danh sách không thể nói một đằng, câu đếm làm một nẻo.
/// </summary>
public sealed class CatalogReferenceColumnsTests
{
    /// <summary>Danh mục → (cột khai cạnh bộ đếm, hậu tố tên cột trỏ về nó, dịch vụ có lệnh Xoá).</summary>
    private static readonly IReadOnlyDictionary<string, (IReadOnlyList<CatalogReferenceColumn> Declared, string Suffix, Type Service)> Catalogs =
        new Dictionary<string, (IReadOnlyList<CatalogReferenceColumn>, string, Type)>
        {
            ["Zone"] = (ZoneService.ReferenceColumns, "ZoneId", typeof(IZoneService)),
            ["Floor"] = (FloorService.ReferenceColumns, "FloorId", typeof(IFloorService)),
            ["RoomType"] = (RoomTypeService.ReferenceColumns, "RoomTypeId", typeof(IRoomTypeService)),
            ["Room"] = (RoomReferenceCounter.ReferenceColumns, "RoomId", typeof(IRoomService)),
            ["Service"] = (ServiceService.ReferenceColumns, "ServiceId", typeof(IServiceService)),
            ["ServiceType"] = (ServiceTypeService.ReferenceColumns, "ServiceTypeId", typeof(IServiceTypeService)),
            ["Unit"] = (UnitService.ReferenceColumns, "UnitId", typeof(IUnitService)),
            ["GuestClass"] = (GuestClassService.ReferenceColumns, "GuestClassId", typeof(IGuestClassService)),
            ["BookingStatus"] = (BookingStatusService.ReferenceColumns, "BookingStatusId", typeof(IBookingStatusService)),
            ["ComplaintCategory"] = (ComplaintCategoryService.ReferenceColumns, "ComplaintCategoryId", typeof(IComplaintCategoryService)),
            ["AdvancedNote"] = (AdvancedNoteService.ReferenceColumns, "AdvancedNoteId", typeof(IAdvancedNoteService)),
            ["Payment"] = (PaymentService.ReferenceColumns, "PaymentId", typeof(IPaymentService)),
            ["PartnerGroup"] = (PartnerGroupService.ReferenceColumns, "PartnerGroupId", typeof(IPartnerGroupService)),
            ["Partner"] = (PartnerService.ReferenceColumns, "PartnerId", typeof(IPartnerService)),
            ["Product"] = (ProductService.ReferenceColumns, "ProductId", typeof(IProductService)),
            ["Warehouse"] = (WarehouseService.ReferenceColumns, "WarehouseId", typeof(IWarehouseService)),
            ["Customer"] = (CustomerReferenceCounter.ReferenceColumns, "CustomerId", typeof(ICustomerService)),
            ["NotificationTemplate"] = (NotificationTemplateService.ReferenceColumns, "TemplateId", typeof(INotificationTemplateService)),
        };

    /// <summary>Cột trỏ về danh mục mà CỐ Ý không chặn Xoá: <c>Bảng.Cột</c> → lý do.</summary>
    private static readonly IReadOnlyDictionary<string, string> Ignored = new Dictionary<string, string>
    {
        ["RoomConnection.RoomId"] = "bảng nối, xoá cùng phòng (R-02-05-14)",
        ["RoomConnection.ConnectedRoomId"] = "bảng nối, xoá cùng phòng (R-02-05-14)",
        ["RoomAdvancedNote.RoomId"] = "bảng nối, xoá cùng phòng (R-02-05-14)",
        ["ProductsService.ProductId"] = "dòng gắn sản phẩm vào dịch vụ, không phải dữ liệu phát sinh (R-02-11-13)",
        ["ProductsService.ServiceId"] = "dòng gắn sản phẩm vào dịch vụ, không phải dữ liệu phát sinh (R-02-10-37)",
        ["ChannelChange.RoomTypeId"] = "hộp gửi đi của đồng bộ kênh bán, không màn / báo cáo nào đọc tên từ đây; đối chiếu định kỳ tự ghi dòng cho mọi loại đang dùng nên đếm vào thì loại tạo nhầm không xoá được",
        ["CustomerChannelConsent.CustomerId"] = "dòng đồng ý nhận tin, xoá cùng hồ sơ (R-03-03-37)",
        ["BatchOperationItem.CustomerId"] = "nhật ký của lô Nhập danh sách khách, không phải báo cáo; khách còn ở phòng đã được ReservationRoomCustomer đếm — đếm thêm ở đây thì hồ sơ nhập nhầm đã gỡ khỏi phòng vẫn không xoá được",
    };

    /// <summary>
    /// Hậu tố cột KHÔNG trỏ về danh mục nào (bản ghi nghiệp vụ, mã của lõi, hoặc đa hình đã khai tay) → lý do. So theo hậu tố DÀI NHẤT nên <c>ReservationRoomId</c> không bị nhận nhầm là <c>RoomId</c>.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string> NotCatalog = new[]
    {
        ("bản ghi nghiệp vụ, không phải danh mục xoá tay",
            "ReservationId ReservationRoomId TransactionId TransactionItemId EInvoiceId EInvoiceItemId ShiftId ShiftDefinitionId StockCountId StockMovementId StockReceiptId TransferId PartnerReceiptId " +
            "ReversesReceiptId NightAuditLogId StayDeclarationId LastExportId ExportId BatchId TemplateLogId PreviousLogId RelatedInvoiceId TicketPriceEALCheckInId TicketPriceForHourId ReferentId"),
        ("cấu hình / mã không có lệnh Xoá ở PMS", "ProviderConfigId ProviderInvoiceId IssueRequestId ProviderMessageId SourceEventId ConsumedByEventId RatePlanId"),
        ("mã của lõi (người dùng, quốc tịch, đơn vị), không phải danh mục PMS", "UserId CareStaffId NationalityId DepartmentMappingId"),
        ("cột đa hình, khai tay trong ReferenceColumns của Phòng / Đối tác / Khách", "TargetId BuyerSourceId"),
    }.SelectMany(g => g.Item2.Split(' ').Select(s => (Suffix: s, Reason: g.Item1))).ToDictionary(x => x.Suffix, x => x.Reason);

    private static readonly Regex Column = new(@"^\s+\[?([A-Za-z0-9_]+?)\]?\s+(int|bigint|smallint|tinyint|n?varchar)\b", RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static List<(string Table, string Name)> ReferenceLikeColumns()
    {
        var dir = Path.Combine(RepoPaths.Contracts, "_architecture", "sql-table");
        return Directory.EnumerateFiles(dir, "*.sql")
            .SelectMany(f => Column.Matches(File.ReadAllText(f)).Select(m => (Table: Path.GetFileNameWithoutExtension(f), Name: m.Groups[1].Value)))
            .Where(c => (c.Name.EndsWith("Id", StringComparison.Ordinal) || c.Name.EndsWith("Ids", StringComparison.Ordinal))
                        && c.Name is not ("Id" or "HotelId" or "RequestId" or "EventId"))
            .Distinct()
            .ToList();
    }

    private static string? LongestSuffix(string column, IEnumerable<string> suffixes)
    {
        var name = column.EndsWith("Ids", StringComparison.Ordinal) ? column[..^1] : column;
        if (name == "MergedIntoId") return "CustomerId";
        return suffixes.Where(s => name.EndsWith(s, StringComparison.Ordinal)).OrderByDescending(s => s.Length).FirstOrDefault();
    }

    [Fact]
    public void MoiCotTroVeDanhMuc_TrongDdl_DuocDemHoacBoQuaCoLyDo()
    {
        var columns = ReferenceLikeColumns();
        columns.Count.Should().BeGreaterThan(90, "bộ quét DDL ra ít bất thường là xanh giả");
        var suffixes = Catalogs.Values.Select(c => c.Suffix).Concat(NotCatalog.Keys).ToList();

        var unknown = new List<string>();
        var uncounted = new List<string>();
        var usedIgnores = new HashSet<string>();
        foreach (var (table, name) in columns)
        {
            var suffix = LongestSuffix(name, suffixes);
            if (suffix is null)
            {
                unknown.Add($"{table}.{name}");
                continue;
            }

            var catalog = Catalogs.FirstOrDefault(c => c.Value.Suffix == suffix);
            if (catalog.Key is null) continue;
            var id = $"{table}.{name}";
            if (catalog.Value.Declared.Contains(new CatalogReferenceColumn(table, name))) continue;
            if (Ignored.ContainsKey(id)) usedIgnores.Add(id);
            else uncounted.Add($"{id} → {catalog.Key}");
        }

        unknown.Should().BeEmpty("cột Id chưa phân loại: trỏ về danh mục nào thì đặt tên theo hậu tố của danh mục, không thì khai ở NotCatalog kèm lý do");
        uncounted.Should().BeEmpty("cột trỏ về danh mục mà Xoá chưa đếm — bổ sung câu đếm + ReferenceColumns, hoặc khai ở Ignored kèm lý do");
        Ignored.Keys.Except(usedIgnores).Should().BeEmpty("dòng bỏ qua không còn cần — gỡ đi");
        var existing = columns.ToHashSet();
        Catalogs.SelectMany(c => c.Value.Declared).Where(d => !existing.Contains((d.Table, d.Column))).Should().BeEmpty("cặp khai trong ReferenceColumns phải có thật trong DDL");
    }

    [Theory]
    [InlineData("UseReservationRoomId", "ReservationRoomId")]
    [InlineData("DefaultPartnerId", "PartnerId")]
    [InlineData("ParentServiceTypeId", "ServiceTypeId")]
    [InlineData("ConnectedRoomId", "RoomId")]
    [InlineData("MergedIntoId", "CustomerId")]
    public void BoQuet_NhanCotCoTienTo(string column, string expected)
        => LongestSuffix(column, Catalogs.Values.Select(c => c.Suffix).Concat(NotCatalog.Keys)).Should().Be(expected);

    public static TheoryData<string, string, string> Pairs()
    {
        var data = new TheoryData<string, string, string>();
        foreach (var (catalog, info) in Catalogs)
        foreach (var column in info.Declared)
            data.Add(catalog, column.Table, column.Column);
        return data;
    }

    public static TheoryData<string> Names() => [.. Catalogs.Keys];

    [Theory]
    [MemberData(nameof(Pairs))]
    public async Task Xoa_BiChan_KhiCoDongOCapDaKhai(string catalog, string table, string column)
    {
        var (status, message) = await DeleteAsync(catalog, (table, column));

        status.Should().BeFalse($"Xoá {catalog} phải đếm {table}.{column}");
        message.Should().Match(m => m.StartsWith("Không thể xoá vì đã có ") || m.Contains("cấu hình"), "phải bị chặn vì đang được dùng, không phải vì lỗi khác");
    }

    /// <summary>Đối chứng: không gieo dòng tham chiếu thì Xoá thành công — nếu không, các ca trên «bị chặn» vì giàn thử hỏng.</summary>
    [Theory]
    [MemberData(nameof(Names))]
    public async Task Xoa_ThanhCong_KhiKhongCoThamChieu(string catalog)
    {
        var (status, message) = await DeleteAsync(catalog, null);

        status.Should().BeTrue(message);
    }

    private static async Task<(bool Status, string Message)> DeleteAsync(string catalog, (string Table, string Column)? reference)
    {
        HttpContextStub.EnsureInit();
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        await using var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();

        var seeder = new CatalogRowSeeder(db, connection);
        var row = new Dictionary<string, object> { ["Id"] = 100 };
        if (catalog == "NotificationTemplate") row["TriggerCode"] = "EV-01";   // đọc hàng này đòi mã loại thông báo hợp lệ
        seeder.Insert(catalog, row);
        if (reference is { } pair) SeedReference(seeder, catalog, pair.Table, pair.Column);

        var services = PmsModuleFullWiringTests.Compose(connection);
        services.AddSingleton<PTCore.Application.ICurrentUserService>(new FakeCurrentUserService(11) { UserId = 7 });
        services.AddScoped<PTCore.AspNetCore.IAuthorizedUserResolver>(_ => new FakeAuthorizedUserResolver());
        services.Replace(ServiceDescriptor.Scoped<IHotelResolver>(_ => new FakeHotelResolver(new Dictionary<int, int> { [11] = 1 })));
        services.AddScoped<PTCore.Application.IResponseService>(sp => new ResponseService(sp.GetRequiredService<IMapper>(), new NoOpUserMappingService()));
        services.AddKeyedScoped<PTCore.Persistence.Base.ITransactionExecutor>(RepositoryRole.Operational, (sp, _) => new TransactionExecutor(sp.GetRequiredService<OperationalContext>()));
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var hotel = scope.ServiceProvider.GetRequiredService<IHotelContext>();
        await hotel.PrefetchAsync();
        ((ProbeOperationalContext)scope.ServiceProvider.GetRequiredService<OperationalContext>()).Ambient = hotel;

        var type = Catalogs[catalog].Service;
        var service = scope.ServiceProvider.GetRequiredService(type);
        var task = (Task)service.GetType().GetMethod("Delete", [typeof(int), typeof(CancellationToken)])!.Invoke(service, [100, CancellationToken.None])!;
        await task;
        var response = task.GetType().GetProperty("Result")!.GetValue(task)!;
        return ((bool)response.GetType().GetProperty("Status")!.GetValue(response)!, (string)response.GetType().GetProperty("Message")!.GetValue(response)!);
    }

    private static void SeedReference(CatalogRowSeeder seeder, string catalog, string table, string column)
    {
        var values = new Dictionary<string, object> { [column] = 100 };
        switch (table, column)
        {
            case ("BatchOperationItem", "TargetId"):
                seeder.Insert("BatchOperation", new() { ["BatchId"] = 900, ["OperationType"] = "HousekeepingStatus.Clean" });
                values = new() { [column] = 100, ["BatchId"] = 900 };
                break;
            case ("EInvoice", "BuyerSourceId"):
                values["BuyerSourceType"] = catalog == "Partner" ? 1 : 2;
                break;
        }

        seeder.Insert(table, values);
    }
}
