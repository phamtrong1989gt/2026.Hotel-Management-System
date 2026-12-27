using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.SqlServer;

/// <summary>
/// Khoá dòng ngày hệ thống trên SQL Server THẬT (review kiến trúc K2-2, A-238). Đóng ngày giữ khoá ĐỘC QUYỀN thì MỌI module ghi theo ngày phải chờ, dù câu khoá chia sẻ của chúng đọc cột nào và máy chủ chọn đường đọc nào;
/// lệch nhau là lọt một khoản tiền mang ngày vừa đóng sau khi đã niêm phong số. Khách sạn khác trên cùng CSDL thì không được chờ.
/// Cần biến môi trường <c>TEST_PMS_SQLSERVER</c> (xem <see cref="PmsSqlServerDatabase"/>); vắng ⇒ BỎ QUA có lý do, KHÔNG phải «xanh».
/// </summary>
public sealed class SystemDateLockSqlServerTests(SystemDateLockFixture fixture) : IClassFixture<SystemDateLockFixture>
{
    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(700);

    /// <summary>Mọi cửa lấy khoá chia sẻ ngày hệ thống của phần mềm; thêm module ghi theo ngày thì thêm một dòng.</summary>
    private static readonly IReadOnlyDictionary<string, Func<DbContext, IHotelContext, TimeSpan, Task<bool>>> SharedDoors = new Dictionary<string, Func<DbContext, IHotelContext, TimeSpan, Task<bool>>>
    {
        ["Folio"] = async (db, hotel, wait) => await ((IFolioRowLock)new TransactionRepository(db, Cache(), hotel)).LockSystemDateAsync(wait) is not null,
        ["Đặt phòng"] = async (db, hotel, wait) => await ((IReservationRowLock)new ReservationRepository(db, Cache(), hotel)).LockSystemDateAsync(wait) is not null,
        ["Phiếu thu đối tác"] = async (db, hotel, wait) => await ((IPartnerReceiptRowLock)new PartnerReceiptRepository(db, Cache(), hotel)).LockSystemDateAsync(wait) is not null,
        ["Hoá đơn"] = async (db, hotel, wait) => await ((IEInvoiceRowLock)new EInvoiceRepository(db, Cache(), hotel)).LockSystemDateAsync(wait) is not null,
        ["Kho"] = async (db, hotel, wait) => await ((IStockTransferRowLock)new StockTransferRepository(db, Cache(), hotel)).LockSystemDateAsync(wait) is not null,
        ["Ca"] = (db, hotel, wait) => ((IShiftRowLock)new ShiftRepository(db, Cache(), hotel)).LockSystemTimeSharedAsync(wait),
    };

    /// <summary>Tên các cửa cho xUnit.</summary>
    public static TheoryData<string> Doors => [.. SharedDoors.Keys];

    [SkippableTheory]
    [MemberData(nameof(Doors))]
    public async Task DongNgayDangGiuKhoa_LenhGhiCungKhachSan_PhaiCho(string door)
    {
        var database = DatabaseOrSkip();
        await using var closing = await ExclusiveAsync(database, fixture.HotelA);

        var error = await Record.ExceptionAsync(() => SharedAsync(database, door, fixture.HotelA));

        error.Should().NotBeNull($"{door} phải chờ Đóng ngày rồi báo đang bận, không được lấy khoá chia sẻ song song");
        error!.GetType().Name.Should().EndWith("LockTimeoutException");
    }

    [SkippableTheory]
    [MemberData(nameof(Doors))]
    public async Task DongNgayDangGiuKhoa_KhachSanKhac_KhongPhaiCho(string door)
    {
        var database = DatabaseOrSkip();
        await using var closing = await ExclusiveAsync(database, fixture.HotelA);

        (await SharedAsync(database, door, fixture.HotelB)).Should().BeTrue($"{door} của khách sạn khác không liên quan tới lượt Đóng ngày này");
    }

    [SkippableTheory]
    [MemberData(nameof(Doors))]
    public async Task LenhGhiDangGiuKhoa_DongNgayPhaiCho_KhachSanKhacThiKhong(string door)
    {
        var database = DatabaseOrSkip();
        await using var db = database.NewContext(new FixedHotelContext(fixture.HotelA));
        await using var writing = await db.Database.BeginTransactionAsync();
        (await SharedDoors[door](db, new FixedHotelContext(fixture.HotelA), Short)).Should().BeTrue();

        var same = await Record.ExceptionAsync(async () => await (await ExclusiveAsync(database, fixture.HotelA)).DisposeAsync());
        var other = await Record.ExceptionAsync(async () => await (await ExclusiveAsync(database, fixture.HotelB)).DisposeAsync());

        same.Should().BeOfType<TimeSystemLockTimeoutException>($"{door} đang ghi dở thì Đóng ngày phải chờ");
        other.Should().BeNull($"{door} của khách sạn A không được chặn Đóng ngày của khách sạn B");
    }

    /// <summary>Đường đọc do máy chủ chọn (theo thống kê) có thể đổi; khoá độc quyền phải chạm CẢ khoá của chỉ mục duy nhất LẪN dòng gốc để đường nào cũng gặp.</summary>
    [SkippableTheory]
    [InlineData("SELECT [Date] FROM dbo.TimeSystem WITH (HOLDLOCK, ROWLOCK, INDEX(1)) WHERE HotelId = @hotel")]
    [InlineData("SELECT [Id] FROM dbo.TimeSystem WITH (HOLDLOCK, ROWLOCK, INDEX(UX_TimeSystem_HotelId)) WHERE HotelId = @hotel")]
    public async Task KhoaDocQuyen_ChanMoiDuongDoc(string sharedSql)
    {
        var database = DatabaseOrSkip();
        await using var closing = await ExclusiveAsync(database, fixture.HotelA);

        var error = await Record.ExceptionAsync(async () => await (await database.HoldAsync("SET LOCK_TIMEOUT 700; " + sharedSql, ("@hotel", fixture.HotelA))).DisposeAsync());

        error.Should().BeOfType<Microsoft.Data.SqlClient.SqlException>().Which.Number.Should().Be(1222);
    }

    /// <summary>R-11-02-36: từ lúc Đóng ngày khoá chia sẻ các phòng tới khi xong, lệnh sửa một phòng (đổi loại, ngừng, trạng thái buồng) phải chờ — nếu không, số phòng khả dụng chụp lúc đóng lệch với dữ liệu.</summary>
    [SkippableFact]
    public async Task DongNgayKhoaPhong_LenhSuaPhongPhaiCho()
    {
        var database = DatabaseOrSkip();
        var hotel = new FixedHotelContext(fixture.HotelA);
        await using var closing = database.NewContext(hotel);
        await closing.Database.BeginTransactionAsync();
        await ((ITimeSystemRowLock)new TimeSystemRepository(closing, Cache(), hotel)).LockHotelRoomsSharedAsync(Short);

        await using var editing = database.NewContext(hotel);
        await editing.Database.BeginTransactionAsync();
        var error = await Record.ExceptionAsync(() => ((IReservationRowLock)new ReservationRepository(editing, Cache(), hotel)).LockRoomsAsync([fixture.RoomOfA], RowLockMode.Exclusive, Short));

        error.Should().BeOfType<ReservationLockTimeoutException>();
    }

    private PmsSqlServerDatabase DatabaseOrSkip()
    {
        PmsSqlServerDatabase.ServerOrSkip();
        return fixture.Database!;
    }

    private static MemoryCache Cache() => new(new MemoryCacheOptions());

    /// <summary>Mở một giao dịch như Đóng ngày và lấy khoá độc quyền; giải phóng = rollback.</summary>
    private static async Task<IAsyncDisposable> ExclusiveAsync(PmsSqlServerDatabase database, int hotelId)
    {
        var hotel = new FixedHotelContext(hotelId);
        var db = database.NewContext(hotel);
        try
        {
            await db.Database.BeginTransactionAsync();
            (await ((ITimeSystemRowLock)new TimeSystemRepository(db, Cache(), hotel)).LockSystemTimeExclusiveAsync(Short)).Should().BeTrue();
            return db;   // huỷ context = rollback giao dịch đang mở
        }
        catch
        {
            await db.DisposeAsync();
            throw;
        }
    }

    private static async Task<bool> SharedAsync(PmsSqlServerDatabase database, string door, int hotelId)
    {
        var hotel = new FixedHotelContext(hotelId);
        await using var db = database.NewContext(hotel);
        await using var transaction = await db.Database.BeginTransactionAsync();
        return await SharedDoors[door](db, hotel, Short);
    }
}
