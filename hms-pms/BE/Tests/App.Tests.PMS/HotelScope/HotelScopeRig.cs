using App.Api.PMS.Persistence;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// Giàn thử cho H1: SQLite in-memory (một kết nối giữ mở), hai khách sạn có dữ liệu, resolver giả «đơn vị → khách sạn»
/// (<see cref="Dept1"/> → khách sạn 1, <see cref="Dept2"/> → khách sạn 2, <see cref="DeptUnmapped"/> chưa ánh xạ) và bộ kiểm vai trò giả (mặc định giữ mọi vai trò).
/// <para>Dữ liệu dựng sẵn (nạp bằng context THÔ, không qua mã đang kiểm) — <c>TestHotelEntity</c>: H1-A (10) · H1-B (20) của khách sạn 1; H2-A (100) · H2-B (200) của khách sạn 2.
/// <c>TestSharedEntity</c>: «Chung» (HotelId trống) · «S-H1» (khách sạn 1) · «S-H2» (khách sạn 2).</para>
/// </summary>
public sealed class HotelScopeRig : IDisposable
{
    /// <summary>Đơn vị ánh xạ tới khách sạn 1.</summary>
    public const int Dept1 = 11;

    /// <summary>Đơn vị ánh xạ tới khách sạn 2.</summary>
    public const int Dept2 = 22;

    /// <summary>Đơn vị CHƯA gán khách sạn.</summary>
    public const int DeptUnmapped = 99;

    private readonly List<DbContext> _contexts = new();
    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    /// <summary>Tạo giàn thử + dựng schema + nạp dữ liệu hai khách sạn.</summary>
    public HotelScopeRig()
    {
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        Resolver = new FakeHotelResolver(new Dictionary<int, int> { [Dept1] = 1, [Dept2] = 2 });
        Users = new FakeAuthorizedUserResolver();

        using var seed = NewRawDbUntracked();
        seed.Database.EnsureCreated();
        seed.AddRange(
            new TestHotelEntity { HotelId = 1, Name = "H1-A", Amount = 10 },
            new TestHotelEntity { HotelId = 1, Name = "H1-B", Amount = 20 },
            new TestHotelEntity { HotelId = 2, Name = "H2-A", Amount = 100 },
            new TestHotelEntity { HotelId = 2, Name = "H2-B", Amount = 200 },
            new TestSharedEntity { HotelId = null, Name = "Chung" },
            new TestSharedEntity { HotelId = 1, Name = "S-H1" },
            new TestSharedEntity { HotelId = 2, Name = "S-H2" },
            new TestSoftDeleteEntity { HotelId = 1, Name = "SD-1" },
            new TestSoftDeleteEntity { HotelId = 1, Name = "SD-1-xoa", IsDeleted = true },
            new TestSoftDeleteEntity { HotelId = 2, Name = "SD-2" },
            new TestSoftDeleteEntity { HotelId = 2, Name = "SD-2-xoa", IsDeleted = true },
            new TestHotelMapEntity { DepartmentId = Dept1, HotelId = 1 },
            new TestHotelMapEntity { DepartmentId = Dept2, HotelId = 2 },
            new TestHotelRoot { Name = "Khach san 1" },   // Id 1 — khớp HotelId 1 (H1b: khách sạn «có từ trước»)
            new TestHotelRoot { Name = "Khach san 2" });  // Id 2
        seed.SaveChanges();

        Hotel1Ids = seed.Set<TestHotelEntity>().Where(x => x.HotelId == 1).OrderBy(x => x.Id).Select(x => x.Id).ToList();
        Hotel2Ids = seed.Set<TestHotelEntity>().Where(x => x.HotelId == 2).OrderBy(x => x.Id).Select(x => x.Id).ToList();
        SharedCommonId = seed.Set<TestSharedEntity>().Single(x => x.Name == "Chung").Id;
        SharedHotel1Id = seed.Set<TestSharedEntity>().Single(x => x.Name == "S-H1").Id;
        SharedHotel2Id = seed.Set<TestSharedEntity>().Single(x => x.Name == "S-H2").Id;
    }

    /// <summary>Kết nối SQLite giữ mở (đóng là mất dữ liệu).</summary>
    public SqliteConnection Connection { get; }

    /// <summary>Resolver giả dùng chung (đếm số lần gọi).</summary>
    public FakeHotelResolver Resolver { get; }

    /// <summary>Bộ kiểm vai trò giả dùng chung (mặc định giữ mọi vai trò).</summary>
    public FakeAuthorizedUserResolver Users { get; }

    /// <summary>Id các dòng <c>TestHotelEntity</c> của khách sạn 1.</summary>
    public IReadOnlyList<int> Hotel1Ids { get; }

    /// <summary>Id các dòng <c>TestHotelEntity</c> của khách sạn 2.</summary>
    public IReadOnlyList<int> Hotel2Ids { get; }

    /// <summary>Id mẫu chung (<c>HotelId</c> trống).</summary>
    public int SharedCommonId { get; }

    /// <summary>Id mẫu riêng của khách sạn 1.</summary>
    public int SharedHotel1Id { get; }

    /// <summary>Id mẫu riêng của khách sạn 2.</summary>
    public int SharedHotel2Id { get; }

    /// <summary>Bộ nhớ đệm dùng cho repository thử.</summary>
    public IMemoryCache Cache => _cache;

    /// <summary>Mở thêm một DbContext CÓ phạm vi trên kết nối chung, CHƯA gắn ngữ cảnh (rig tự dispose); gắn bằng <c>Ambient</c> hoặc qua DI.</summary>
    /// <returns>Context mới.</returns>
    public HotelScopeTestDbContext NewDb()
    {
        var db = new HotelScopeTestDbContext(new DbContextOptionsBuilder<HotelScopeTestDbContext>().UseSqlite(Connection).Options);
        _contexts.Add(db);
        return db;
    }

    /// <summary>Như <see cref="NewDb()"/> nhưng đã gắn <paramref name="context"/> làm ngữ cảnh khách sạn của request.</summary>
    /// <param name="context">Ngữ cảnh khách sạn.</param>
    /// <returns>Context mới đã gắn ngữ cảnh.</returns>
    public HotelScopeTestDbContext NewDb(HotelContext context)
    {
        var db = NewDb();
        db.Ambient = context;
        return db;
    }

    /// <summary>Mở một context THÔ (không phạm vi) trên kết nối chung để đọc kiểm chứng / nạp thêm dữ liệu (rig tự dispose).</summary>
    /// <returns>Context thô.</returns>
    public HotelScopeRawDbContext NewRawDb()
    {
        var db = NewRawDbUntracked();
        _contexts.Add(db);
        return db;
    }

    /// <summary>Giao context dựng ngoài rig cho rig dispose cuối test.</summary>
    /// <typeparam name="TContext">Kiểu context.</typeparam>
    /// <param name="context">Context cần theo dõi.</param>
    /// <returns>Chính <paramref name="context"/>.</returns>
    public TContext Own<TContext>(TContext context) where TContext : DbContext
    {
        _contexts.Add(context);
        return context;
    }

    /// <summary>Ngữ cảnh khách sạn thật cho request có <c>DepartmentId</c> cho trước (0 = không mang đơn vị).</summary>
    /// <param name="departmentId">Đơn vị đang chọn.</param>
    /// <returns>Ngữ cảnh mới (resolver giả + bộ kiểm vai trò giả dùng chung của rig).</returns>
    public HotelContext NewContext(int departmentId) => new(new FakeCurrentUserService(departmentId), Users, Resolver, NullLogger<HotelContext>.Instance);

    /// <summary>Như <see cref="NewContext(int)"/> nhưng dùng nhật ký cho trước (để test khẳng định đã ghi lỗi hạ tầng).</summary>
    /// <param name="departmentId">Đơn vị đang chọn.</param>
    /// <param name="logger">Nhật ký ghi nhận.</param>
    /// <returns>Ngữ cảnh mới.</returns>
    public HotelContext NewContext(int departmentId, ILogger<HotelContext> logger) => new(new FakeCurrentUserService(departmentId), Users, Resolver, logger);

    /// <summary>Dữ liệu cho <c>[MemberData]</c>: chạy test trên CẢ HAI loại context (<see cref="HotelContextKind"/>).</summary>
    /// <returns>Hai bộ tham số.</returns>
    public static IEnumerable<object[]> Kinds() => [[HotelContextKind.Test], [HotelContextKind.Operational]];

    /// <summary>
    /// Hàm làm gì: dựng DbContext CÓ phạm vi loại <paramref name="kind"/> gắn <paramref name="hotel"/> làm ngữ cảnh khách sạn của request (rig tự dispose). Tham số: <paramref name="kind"/> — loại context; <paramref name="hotel"/> — ngữ cảnh.
    /// Trả về: context có phạm vi (test hoặc <c>OperationalContext</c> thật). Tác dụng phụ: mở context trên kết nối chung.
    /// </summary>
    /// <param name="kind">Loại context.</param>
    /// <param name="hotel">Ngữ cảnh khách sạn của request.</param>
    /// <returns>Context có phạm vi.</returns>
    public HotelScopedDbContext NewScopedDb(HotelContextKind kind, HotelContext hotel)
        => kind == HotelContextKind.Test
            ? NewDb(hotel)
            : Own(new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options) { Ambient = hotel });

    /// <summary>
    /// Hàm làm gì: một «request» đầy đủ — ngữ cảnh khách sạn đã PHÂN GIẢI TRƯỚC (<c>PrefetchAsync</c> — việc <c>HotelScopeViolationFilter</c> làm ở đầu action, vì truy vấn / hàm đồng bộ về sau chỉ ĐỌC giá trị đã nhớ) + DbContext loại <paramref name="kind"/>.
    /// Tham số: <paramref name="kind"/> — loại context; <paramref name="departmentId"/> — đơn vị đang chọn. Trả về: (context, ngữ cảnh). Tác dụng phụ: có thể gọi resolver giả một lần.
    /// </summary>
    /// <param name="kind">Loại context.</param>
    /// <param name="departmentId">Đơn vị đang chọn.</param>
    /// <returns>Context và ngữ cảnh khách sạn.</returns>
    public async Task<(HotelScopedDbContext Db, HotelContext Hotel)> RequestAsync(HotelContextKind kind, int departmentId)
    {
        var hotel = NewContext(departmentId);
        await hotel.PrefetchAsync();
        return (NewScopedDb(kind, hotel), hotel);
    }

    /// <summary>Repository <see cref="TestHotelRepository"/> chạy trên context THÔ (KHÔNG lớp 1) — chỉ lớp phòng thủ thứ hai của repository đứng giữa dữ liệu và người gọi.</summary>
    /// <param name="departmentId">Đơn vị đang chọn.</param>
    /// <returns>Repository + context thô + ngữ cảnh.</returns>
    public RawRepoScope<TestHotelRepository> HotelOnRaw(int departmentId)
    {
        var context = NewContext(departmentId);
        var db = NewRawDb();
        return new(new TestHotelRepository(db, _cache, context), db, context);
    }

    /// <summary>Repository <see cref="TestSharedRepository"/> (chặn ghi mẫu chung) chạy trên context THÔ.</summary>
    /// <param name="departmentId">Đơn vị đang chọn.</param>
    /// <returns>Repository + context thô + ngữ cảnh.</returns>
    public RawRepoScope<TestSharedRepository> SharedOnRaw(int departmentId)
    {
        var context = NewContext(departmentId);
        var db = NewRawDb();
        return new(new TestSharedRepository(db, _cache, context), db, context);
    }

    /// <summary>Repository <see cref="TestSharedWritableRepository"/> (mở ghi mẫu chung) chạy trên context THÔ.</summary>
    /// <param name="departmentId">Đơn vị đang chọn.</param>
    /// <returns>Repository + context thô + ngữ cảnh.</returns>
    public RawRepoScope<TestSharedWritableRepository> SharedWritableOnRaw(int departmentId)
    {
        var context = NewContext(departmentId);
        var db = NewRawDb();
        return new(new TestSharedWritableRepository(db, _cache, context), db, context);
    }

    /// <summary>Repository <see cref="TestSoftDeleteRepository"/> (entity có bộ lọc xoá mềm «SoftDelete» + phạm vi) trên context CÓ phạm vi (lớp 1 + lớp 2).</summary>
    /// <param name="departmentId">Đơn vị đang chọn.</param>
    /// <returns>Repository + context + ngữ cảnh.</returns>
    public RepoScope<TestSoftDeleteRepository> SoftDelete(int departmentId)
    {
        var context = NewContext(departmentId);
        var db = NewDb(context);
        return new(new TestSoftDeleteRepository(db, _cache, context), db, context);
    }

    /// <summary>Repository <see cref="TestHotelRepository"/> của một request thuộc đơn vị <paramref name="departmentId"/>.</summary>
    /// <param name="departmentId">Đơn vị đang chọn.</param>
    /// <returns>Repository + context + ngữ cảnh.</returns>
    public RepoScope<TestHotelRepository> Hotel(int departmentId)
    {
        var context = NewContext(departmentId);
        var db = NewDb(context);
        return new(new TestHotelRepository(db, _cache, context), db, context);
    }

    /// <summary>Repository <see cref="TestSharedRepository"/> (chặn ghi mẫu chung) của một request.</summary>
    /// <param name="departmentId">Đơn vị đang chọn.</param>
    /// <returns>Repository + context + ngữ cảnh.</returns>
    public RepoScope<TestSharedRepository> Shared(int departmentId)
    {
        var context = NewContext(departmentId);
        var db = NewDb(context);
        return new(new TestSharedRepository(db, _cache, context), db, context);
    }

    /// <summary>Repository <see cref="TestSharedWritableRepository"/> (mở ghi mẫu chung) của một request.</summary>
    /// <param name="departmentId">Đơn vị đang chọn.</param>
    /// <returns>Repository + context + ngữ cảnh.</returns>
    public RepoScope<TestSharedWritableRepository> SharedWritable(int departmentId)
    {
        var context = NewContext(departmentId);
        var db = NewDb(context);
        return new(new TestSharedWritableRepository(db, _cache, context), db, context);
    }

    /// <summary>Đọc THẲNG CSDL (context thô, không qua repository / bộ lọc) toàn bộ <c>TestHotelEntity</c> theo Id — để khẳng định kết quả thật sau khi ghi.</summary>
    /// <returns>Mọi dòng, không theo dõi.</returns>
    public List<TestHotelEntity> RawHotelRows()
    {
        using var db = NewRawDbUntracked();
        return db.Set<TestHotelEntity>().AsNoTracking().OrderBy(x => x.Id).ToList();
    }

    /// <summary>Đọc THẲNG CSDL toàn bộ <c>TestSoftDeleteEntity</c> (bỏ bộ lọc xoá mềm) theo Id — đóng vai bảng Kho của K77.</summary>
    /// <returns>Mọi dòng, không theo dõi.</returns>
    public List<TestSoftDeleteEntity> RawSoftDeleteRows()
    {
        using var db = NewRawDbUntracked();
        return db.Set<TestSoftDeleteEntity>().IgnoreQueryFilters().AsNoTracking().OrderBy(x => x.Id).ToList();
    }

    /// <summary>Đọc THẲNG CSDL toàn bộ <c>TestHotelRoot</c> (đóng vai bảng Hotel) theo Id.</summary>
    /// <returns>Mọi dòng, không theo dõi.</returns>
    public List<TestHotelRoot> RawRootRows()
    {
        using var db = NewRawDbUntracked();
        return db.Set<TestHotelRoot>().AsNoTracking().OrderBy(x => x.Id).ToList();
    }

    /// <summary>Đọc THẲNG CSDL toàn bộ <c>TestSharedEntity</c> theo Id.</summary>
    /// <returns>Mọi dòng, không theo dõi.</returns>
    public List<TestSharedEntity> RawSharedRows()
    {
        using var db = NewRawDbUntracked();
        return db.Set<TestSharedEntity>().AsNoTracking().OrderBy(x => x.Id).ToList();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var db in _contexts) db.Dispose();
        _cache.Dispose();
        Connection.Dispose();
    }

    private HotelScopeRawDbContext NewRawDbUntracked()
        => new(new DbContextOptionsBuilder<HotelScopeRawDbContext>().UseSqlite(Connection).Options);
}
