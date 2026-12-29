using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PTCore.Application;
using PTCore.Application.Mapping;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// Giàn thử cho <c>HotelService</c> (K77 — H1b): SQLite in-memory (MỘT kết nối giữ mở) + <c>OperationalContext</c> THẬT của host (qua <see cref="ProbeOperationalContext"/>, có bảng Hotel / TaxAndServiceCharge / Warehouse / adm.Log) + ba repository THẬT
/// (<c>HotelRepository</c>, <c>TaxAndServiceChargeRepository</c>, <c>WarehouseRepository</c> — hai cái sau <c>override AllowNewHotelWrites</c>) + <c>HotelContext</c> THẬT với đơn vị CHƯA gán khách sạn (đúng trường hợp khách sạn ĐẦU TIÊN) + <c>TransactionExecutor</c> + <c>LogService</c> THẬT.
/// Chỉ giả những thứ ngoài tầm: danh bạ đơn vị của lõi, bộ phát sự kiện, ánh xạ người dùng, <c>IResponseService</c>.
/// </summary>
public sealed class HotelServiceRig : IDisposable
{
    /// <summary>Đơn vị của vai trò đang dùng — CHƯA gán khách sạn nào (khách sạn đầu tiên).</summary>
    public const int RoleDepartment = 99;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    /// <summary>Dựng giàn thử + schema.</summary>
    /// <param name="roleHotelId">Khách sạn mà đơn vị của vai trò được gán (null = CHƯA gán — khách sạn đầu tiên, mặc định). Đặt khi ca cần đọc chéo mức thuế phí của khách sạn đang sửa (<c>GetAllFromHotelAsync</c> đòi ngữ cảnh khách sạn — GAP G10), vd đổi mức mặc định (A-145).</param>
    /// <param name="channelAvailable">Phần mềm đã nối được với kênh bán (A-251). Mặc định true để các ca cũ thử được đường BẬT; bản chạy thật hiện là false.</param>
    public HotelServiceRig(int? roleHotelId = null, bool channelAvailable = true)
    {
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        Db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        Db.Database.EnsureCreated();

        var resolver = new FakeHotelResolver(roleHotelId is { } roleHotel ? new Dictionary<int, int> { [RoleDepartment] = roleHotel } : new Dictionary<int, int>());   // mặc định không đơn vị nào có khách sạn: ngữ cảnh khách sạn của request RỖNG
        var hotelContext = new HotelContext(new FakeCurrentUserService(RoleDepartment), new FakeAuthorizedUserResolver(), resolver, NullLogger<HotelContext>.Instance);
        hotelContext.PrefetchAsync().GetAwaiter().GetResult();
        Db.Ambient = hotelContext;

        var currentUser = new FakeCurrentUserService(RoleDepartment) { UserId = 7 };
        ServiceUser = new HookableCurrentUserService(RoleDepartment) { UserId = 7 };
        Log = new SwitchableLogService(new LogService(new LogRepository(Db, _cache), currentUser));
        Events = new RecordingEventPublisher();
        Departments = new FakeDepartmentDirectory();
        ResolverCache = new HotelResolverCache();
        References = new FakeReferenceCounter();

        Service = new HotelService(
            ServiceLog,
            new HotelRepository(Db, _cache),
            new TaxAndServiceChargeRepository(Db, _cache, hotelContext),
            new WarehouseRepository(Db, _cache, hotelContext),
            Log,
            Mock.Of<IResponseService>(),
            ServiceUser,
            PTCoreMapping.CreateMapper(new PmsMappingProfile()),
            new App.Tests.PMS.Modules.Zone.IsolationRecorder(new TransactionExecutor(Db), Isolations),   // ghi mức cô lập của mỗi giao dịch (decisions #17: Sửa / Ngừng KHÔNG Serializable)
            new NoOpUserMappingService(),
            Departments,
            References,
            ResolverCache,
            Events,
            Microsoft.Extensions.Options.Options.Create(new ChannelConnectionOptions { Available = channelAvailable }));
    }

    /// <summary>Mức cô lập của mọi giao dịch dịch vụ đã mở (theo thứ tự) — test xoá trước khi đo.</summary>
    public List<System.Data.IsolationLevel> Isolations { get; } = [];

    /// <summary>Người dùng đang đăng nhập của DỊCH VỤ (Id 7) — có móc <c>OnUserIdRead</c> để chèn một thay đổi CSDL «đúng khe» giữa các bước kiểm trước và giao dịch ghi (giả ca TOCTOU / chạy đua).</summary>
    public HookableCurrentUserService ServiceUser { get; }

    /// <summary>Thêm đơn vị <paramref name="departmentId"/> (mã <paramref name="code"/>) rồi THÊM khách sạn bằng K77 với lệnh hợp lệ; khẳng định thành công.</summary>
    /// <param name="code">Mã khách sạn = mã đơn vị.</param>
    /// <param name="name">Tên khách sạn.</param>
    /// <param name="departmentId">Id đơn vị.</param>
    /// <returns>Id khách sạn vừa tạo.</returns>
    public async Task<int> CreateAsync(string code = "KS01", string name = "Khach san 01", int departmentId = 21)
    {
        Departments.Add(departmentId, code, name);
        var response = await Service.CreateHotel(ValidCreate(code, name));
        if (!response.Status) throw new InvalidOperationException("K77 thất bại: " + response.Message + " " + Errors);
        return response.Data!.Id;
    }

    /// <summary>Lệnh Sửa KHÔNG ĐỔI GÌ so với khách sạn K77 vừa tạo bằng <see cref="ValidCreate"/> (mặc định áp cho sáu cột NOT NULL, hai mức mặc định 5 / 10, Status true).</summary>
    /// <param name="id">Id khách sạn.</param>
    /// <param name="code">Mã đang lưu.</param>
    /// <param name="name">Tên đang lưu.</param>
    /// <returns>Lệnh Sửa giữ nguyên mọi giá trị.</returns>
    public static EditHotelCommand UnchangedEdit(int id, string code = "KS01", string name = "Khach san 01") => new()
    {
        Id = id,
        Code = code,
        Name = name,
        TaxCode = "0312345678",
        SettingCheckInTime = "14:00",
        SettingCheckOutTime = "12:00",
        MinutesBlock = 10,
        ResetHousekeepingOnDayClose = HotelDefaults.ResetHousekeepingOnDayClose,   // bắt buộc ở lệnh Sửa (A-142)
        DefaultServiceCharge = HotelDefaults.ServiceChargePercentage,
        DefaultTaxRate = HotelDefaults.DefaultTaxPercentage,
        Status = true,
    };

    /// <summary>
    /// Hàm làm gì: mốc khoá lạc quan HIỆN TẠI của khách sạn (<c>UpdatedDate ?? CreatedDate</c>, A-142) — đúng giá trị giao diện gửi lại ở <c>ExpectedUpdatedDate</c>. Tham số: <paramref name="id"/> — Id khách sạn.
    /// Trả về: mốc, hoặc null khi không có khách sạn đó. Tác dụng phụ: không (đọc AsNoTracking).
    /// </summary>
    /// <param name="id">Id khách sạn.</param>
    /// <returns>Mốc hiện tại hoặc null.</returns>
    public DateTime? Stamp(int id)
    {
        var row = Db.Set<App.Modules.PMS.Domain.Hotel>().AsNoTracking().Where(x => x.Id == id).Select(x => new { x.UpdatedDate, x.CreatedDate }).SingleOrDefault();
        return row is null ? null : CatalogEditStamp.Of(row.UpdatedDate, row.CreatedDate);
    }

    /// <summary>
    /// Hàm làm gì: gọi <c>HotelService.Edit</c> như giao diện — lệnh chưa mang <c>ExpectedUpdatedDate</c> thì điền mốc HIỆN TẠI (hộp vừa mở). Test khoá lạc quan đặt mốc tay rồi gọi thẳng <c>Service.Edit</c>.
    /// Tham số: <paramref name="command"/> — lệnh Sửa. Trả về: phản hồi của dịch vụ. Tác dụng phụ: ghi CSDL như dịch vụ.
    /// </summary>
    /// <param name="command">Lệnh Sửa.</param>
    /// <returns>Phản hồi của dịch vụ.</returns>
    public Task<APIResponse<App.Modules.PMS.Application.DTO.HotelDTO>> EditAsync(EditHotelCommand command)
    {
        command.ExpectedUpdatedDate ??= Stamp(command.Id);
        return Service.Edit(command);
    }

    /// <summary>
    /// Hàm làm gì: gọi <c>HotelService.ChannelSync</c> như giao diện — lệnh chưa mang <c>ExpectedUpdatedDate</c> thì điền mốc HIỆN TẠI (hộp vừa mở / vừa nạp; A-143). Test khoá lạc quan đặt mốc tay rồi gọi thẳng <c>Service.ChannelSync</c>.
    /// Tham số: <paramref name="command"/> — lệnh bật / tắt kết nối kênh bán. Trả về: phản hồi của dịch vụ. Tác dụng phụ: ghi CSDL như dịch vụ.
    /// </summary>
    /// <param name="command">Lệnh ChannelSync.</param>
    /// <returns>Phản hồi của dịch vụ.</returns>
    public Task<APIResponse<App.Modules.PMS.Application.DTO.HotelDTO>> ChannelSyncAsync(HotelChannelSyncCommand command)
    {
        command.ExpectedUpdatedDate ??= Stamp(command.Id);
        return Service.ChannelSync(command);
    }

    /// <summary>Các <c>Action</c> đã ghi vào <c>adm.Log</c> (theo thứ tự ghi).</summary>
    /// <returns>Danh sách chữ nhật ký.</returns>
    public List<string> LogActions() => Rows("SELECT Action FROM \"Log\" ORDER BY Id");

    /// <summary>Nhật ký kỹ thuật của dịch vụ — lộ ngoại lệ mà <c>LogErrorAndReturn</c> đổi thành thông báo chung (để assertion in được nguyên nhân).</summary>
    public ListLogger<HotelService> ServiceLog { get; } = new();

    /// <summary>Lỗi kỹ thuật đã ghi (đưa vào thông điệp assertion) — kèm thông điệp của MỌI ngoại lệ lồng bên trong (vd «UNIQUE constraint failed» của SQLite nằm ở <c>InnerException</c> của <c>DbUpdateException</c>).</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= Microsoft.Extensions.Logging.LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message + InnerMessages(e.Exception) + " @ " + e.Exception.StackTrace?.Split('\n').FirstOrDefault())));

    private static string InnerMessages(Exception exception)
    {
        var text = string.Empty;
        for (var inner = exception.InnerException; inner is not null; inner = inner.InnerException)
            text += " <- " + inner.GetType().Name + ": " + inner.Message;
        return text;
    }

    /// <summary>Kết nối SQLite giữ mở (đóng là mất dữ liệu).</summary>
    public SqliteConnection Connection { get; }

    /// <summary><c>OperationalContext</c> thật dùng chung bởi ba repository + giao dịch + nhật ký của dịch vụ.</summary>
    public ProbeOperationalContext Db { get; }

    /// <summary>Dịch vụ cần thử.</summary>
    public HotelService Service { get; }

    /// <summary>Nhật ký (bọc LogService thật) — đặt <c>Fail</c> để giả sự cố giữa giao dịch.</summary>
    public SwitchableLogService Log { get; }

    /// <summary>Bộ phát sự kiện giả (ghi lại / ném lỗi).</summary>
    public RecordingEventPublisher Events { get; }

    /// <summary>Danh bạ đơn vị giả.</summary>
    public FakeDepartmentDirectory Departments { get; }

    /// <summary>Bộ nhớ đệm resolver THẬT (singleton như ở host) — để khẳng định K77 / đổi Code xoá cache.</summary>
    public HotelResolverCache ResolverCache { get; }

    /// <summary>Bộ đếm DC-12 giả (đặt kết quả / lỗi).</summary>
    public FakeReferenceCounter References { get; }

    /// <summary>Hôm nay theo UTC+7 (phần ngày) — ngày hệ thống bắt đầu hợp lệ không cảnh báo.</summary>
    public static DateTime Today => DateTime.SpecifyKind(AppClock.UtcNow.AddHours(7).Date, DateTimeKind.Unspecified);   // Kind KHÔNG xác định = «đã là giờ Việt Nam» (dịch vụ không cộng thêm 7 giờ)

    /// <summary>Lệnh Thêm hợp lệ (không cảnh báo mềm): mã đơn vị <paramref name="code"/>, MST 10 chữ số, giờ chuẩn, ngày bắt đầu hôm nay.</summary>
    /// <param name="code">Mã đơn vị / khách sạn.</param>
    /// <param name="name">Tên khách sạn.</param>
    /// <returns>Lệnh thêm.</returns>
    public static CreateHotelCommand ValidCreate(string code = "KS01", string name = "Khach san 01") => new()
    {
        Code = code,
        Name = name,
        TaxCode = "0312345678",
        SettingCheckInTime = "14:00",
        SettingCheckOutTime = "12:00",
        InitialBusinessDate = Today,
    };

    /// <summary>Đếm số dòng của một câu SQL thô trên kết nối giữ mở (SQLite bỏ qua schema: <c>dbo.X</c> / <c>adm.Log</c> là bảng <c>X</c> / <c>Log</c>).</summary>
    /// <param name="sql">Câu <c>SELECT COUNT(*) …</c>.</param>
    /// <returns>Số đếm.</returns>
    public long Count(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar());
    }

    /// <summary>Chạy một câu SQL thô KHÔNG trả dòng (INSERT / UPDATE) trên kết nối giữ mở — để chèn «hàng cạnh tranh» ngoài dịch vụ.</summary>
    /// <param name="sql">Câu lệnh.</param>
    public void Execute(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    /// <summary>Đọc các dòng (cột đầu → chuỗi) của một câu SQL thô — để khẳng định giá trị đã ghi.</summary>
    /// <param name="sql">Câu SELECT.</param>
    /// <returns>Mỗi dòng là các cột nối bằng <c>|</c>.</returns>
    public List<string> Rows(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        var rows = new List<string>();
        while (reader.Read())
            rows.Add(string.Join("|", Enumerable.Range(0, reader.FieldCount).Select(i => Convert.ToString(reader.GetValue(i), System.Globalization.CultureInfo.InvariantCulture))));
        return rows;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Db.Dispose();
        _cache.Dispose();
        Connection.Dispose();
    }

    /// <summary>Giả <see cref="IHotelReferenceCounter"/>: trả danh sách đặt tay hoặc ném lỗi đếm.</summary>
    public sealed class FakeReferenceCounter : IHotelReferenceCounter
    {
        /// <summary>Kết quả đếm giả.</summary>
        public List<HotelReferenceCount> Result { get; } = [];

        /// <summary>Khác null ⇒ ném lỗi đếm (fail-closed).</summary>
        public Exception? Fail { get; set; }

        /// <summary>Số lần được gọi.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc />
        public Task<IReadOnlyList<HotelReferenceCount>> CountAsync(int hotelId, CancellationToken cancellationToken = default)
        {
            Calls++;
            if (Fail is not null) throw Fail;
            return Task.FromResult<IReadOnlyList<HotelReferenceCount>>(Result.ToList());
        }
    }
}
