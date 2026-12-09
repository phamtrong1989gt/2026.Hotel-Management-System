using System.Security.Cryptography;
using System.Text;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Room;
using App.Tests.PMS.Modules.ShiftDefinition;
using App.Tests.PMS.Modules.StockTransfer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Application;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Platform.Application.Encryption;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.EInvoiceProvider;

/// <summary>
/// Giàn test HÀNH VI của module hoá đơn điện tử (#33): SQLite in-memory dựng bằng ĐÚNG model EF thật của <see cref="RoomServiceRig"/> (cột mã hoá đi qua bộ chuyển đổi của lõi), hai khách sạn.
/// Bộ mã hoá cột là bản THẬT của lõi (<see cref="ColumnEncryptor"/>) với khoá ngẫu nhiên của tiến trình test — mọi lớp test dùng giàn này thuộc collection <see cref="EncryptionCollection"/> (accessor là biến toàn tiến trình).
/// </summary>
public sealed class EInvoiceRig : IDisposable
{
    /// <summary>Collection xunit: chạy tuần tự các lớp đụng bộ mã hoá toàn tiến trình.</summary>
    public const string EncryptionCollection = "EInvoiceEncryption";

    /// <summary>Đơn vị của khách sạn 1.</summary>
    public const int Dept1 = RoomServiceRig.Dept1;

    /// <summary>Đơn vị của khách sạn 2.</summary>
    public const int Dept2 = RoomServiceRig.Dept2;

    /// <summary>Người dùng đang đăng nhập (giả).</summary>
    public const int ActorId = RoomServiceRig.ActorId;

    /// <summary>Khoá bí mật mẫu — phải không bao giờ xuất hiện ngoài bản mã.</summary>
    public const string Secret = "SECRET-api-0001";

    /// <summary>Giá trị khoá riêng mẫu.</summary>
    public const string TaxCode = "SECRET-taxcode-0002";

    /// <summary>Giá trị khoá riêng mẫu thứ hai.</summary>
    public const string Dvcs = "SECRET-dvcs-0003";

    private static readonly string TestKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    /// <summary>Chữ của MỌI bộ ghi log kỹ thuật (ILogger) đã cấp cho các yêu cầu — để khẳng định khoá không lộ qua log kỹ thuật (A-140).</summary>
    private readonly List<Func<IEnumerable<string>>> _loggerTexts = [];

    /// <summary>Hàm làm gì: đặt bộ mã hoá với khoá test, dựng CSDL và hai khách sạn.</summary>
    public EInvoiceRig()
    {
        UseKey(TestKey);
        Base = new RoomServiceRig();
        Base.SeedRaw("Hotel", ("Id", 1), ("Code", "H1"), ("Name", "Khách sạn Một"), ("DepartmentMappingId", Dept1), ("CreatedDate", "2026-01-01 00:00:00"));
        Base.SeedRaw("Hotel", ("Id", 2), ("Code", "H2"), ("Name", "Khách sạn Hai"), ("DepartmentMappingId", Dept2), ("CreatedDate", "2026-01-01 00:00:00"));
    }

    /// <summary>Giàn dữ liệu nền (truy vấn thô, gieo dòng).</summary>
    public RoomServiceRig Base { get; }

    /// <summary>Hàm làm gì: đặt bộ mã hoá cột toàn tiến trình với khoá <paramref name="base64Key"/> (null = không có khoá chủ).</summary>
    /// <param name="base64Key">Khoá base64 32 byte hoặc null.</param>
    public static void UseKey(string? base64Key)
        => ColumnEncryptorAccessor.Use(new ColumnEncryptor(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Crypto:PartnerKeyEncryptionKey"] = base64Key }).Build()));

    /// <summary>Đổi sang khoá khác (mô phỏng mất / sai khoá chủ).</summary>
    public static void UseOtherKey() => UseKey(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));

    /// <summary>Đặt lại khoá test.</summary>
    public static void RestoreKey() => UseKey(TestKey);

    /// <summary>
    /// Hàm làm gì: dựng MỘT yêu cầu của vai trò thuộc <paramref name="departmentId"/>. Tham số: đơn vị; bộ ghi nhật ký thay thế; việc chạy một lần ngay trước giao dịch ghi (người khác commit chen vào); bộ chạy giao dịch bọc thêm.
    /// </summary>
    /// <param name="departmentId">Đơn vị.</param>
    /// <param name="logOverride">Bộ ghi nhật ký thay thế.</param>
    /// <param name="beforeTransaction">Việc chạy trước giao dịch.</param>
    /// <param name="wrap">Bọc bộ chạy giao dịch.</param>
    /// <returns>Yêu cầu.</returns>
    public EInvoiceProviderRequest Request(
        int departmentId = Dept1, Func<ILogService, ILogService>? logOverride = null, Action? beforeTransaction = null, Func<ITransactionExecutor, ITransactionExecutor>? wrap = null)
    {
        var db = NewDb(departmentId, out var hotel);
        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        ILogService logService = new LogService(new LogRepository(db, _cache), user);
        if (logOverride is not null)
            logService = logOverride(logService);
        ITransactionExecutor executor = new TransactionExecutor(db);
        if (wrap is not null)
            executor = wrap(executor);
        if (beforeTransaction is not null)
            executor = new HookTransactionExecutor(executor, beforeTransaction);
        var recording = new RecordingTransactionExecutor(executor);

        var requests = new CommandRequestRepository(db, _cache, hotel);
        var hotels = new HotelRepository(db, _cache);
        var log = new ListLogger<EInvoiceProviderService>();
        var taxLog = new ListLogger<EInvoiceTaxRateMapService>();
        _loggerTexts.Add(() => log.Entries.Select(e => $"{e.Message}\n{e.Exception}"));
        _loggerTexts.Add(() => taxLog.Entries.Select(e => $"{e.Message}\n{e.Exception}"));
        var service = new EInvoiceProviderService(
            log, new EInvoiceProviderConfigRepository(db, _cache, hotel), new EInvoiceProviderConfigValueRepository(db, _cache, hotel), new EInvoiceSettingRepository(db, _cache, hotel),
            new EInvoiceRepository(db, _cache, hotel), hotels, requests, hotel, logService, user, recording);
        var tax = new EInvoiceTaxRateMapService(
            taxLog, new EInvoiceTaxRateMapRepository(db, _cache, hotel), new TransactionRepository(db, _cache, hotel), hotels, requests, hotel, logService, user, recording);
        return new EInvoiceProviderRequest(db, hotel, service, tax, recording, log);
    }

    /// <summary>Lệnh thêm cấu hình M-Invoice hợp lệ (đủ khoá).</summary>
    /// <param name="requestId">Mã ý định.</param>
    /// <param name="from">Hiệu lực từ.</param>
    /// <param name="confirm">Id dòng mở đã xác nhận.</param>
    /// <returns>Lệnh.</returns>
    public static CreateEInvoiceProviderCommand Create(string requestId, DateTime? from = null, int? confirm = null) => new()
    {
        ProviderCode = "MINVOICE", TemplateNo = "1", SeriesSymbol = "C26TAA", ApiEndpoint = "https://api.example.test", ApiUsername = "user1", ApiSecret = Secret,
        Keys = [Key("MaDvcs", Dvcs), Key("AccountTaxCode", TaxCode)], EnvironmentLabel = EInvoiceEnvironment.Thu, EffectiveFrom = from ?? new DateTime(2026, 1, 1), ConfirmCloseConfigId = confirm, RequestId = requestId,
    };

    /// <summary>Lệnh thêm cấu hình Viettel hợp lệ.</summary>
    /// <param name="requestId">Mã ý định.</param>
    /// <param name="from">Hiệu lực từ.</param>
    /// <returns>Lệnh.</returns>
    public static CreateEInvoiceProviderCommand CreateViettel(string requestId, DateTime? from = null)
    {
        var command = Create(requestId, from);
        command.ProviderCode = "VIETTEL";
        command.Keys = [Key("AccountTaxCode", TaxCode), Key("InvoiceTypeCode", "SECRET-type-0004")];
        return command;
    }

    /// <summary>Một khoá riêng gửi lên.</summary>
    /// <param name="name">Tên.</param>
    /// <param name="value">Giá trị.</param>
    /// <returns>Khoá.</returns>
    public static EInvoiceProviderKeyInput Key(string name, string? value) => new() { KeyName = name, Value = value };

    /// <summary>Lệnh sửa «không đổi gì» dựng từ chi tiết đang mở (khoá để trống = giữ).</summary>
    /// <param name="item">Chi tiết.</param>
    /// <param name="requestId">Mã ý định.</param>
    /// <returns>Lệnh.</returns>
    public static EditEInvoiceProviderCommand EditOf(EInvoiceProviderConfigDetailDTO item, string requestId) => new()
    {
        Id = item.Id, ProviderCode = item.ProviderCode, TemplateNo = item.TemplateNo, SeriesSymbol = item.SeriesSymbol, ApiEndpoint = item.ApiEndpoint, ApiUsername = item.ApiUsername,
        ApiSecret = null, Keys = [], EnvironmentLabel = item.EnvironmentLabel ?? EInvoiceEnvironment.Thu, IsActive = item.IsActive, EffectiveFrom = item.EffectiveFrom, EffectiveTo = item.EffectiveTo,
        ExpectedIsActive = item.IsActive, ExpectedEffectiveTo = item.EffectiveTo, ExpectedUpdatedDate = item.UpdatedDate ?? item.CreatedDate, RequestId = requestId,
    };

    /// <summary>Thêm cấu hình qua dịch vụ (phải thành công), trả chi tiết.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="departmentId">Đơn vị.</param>
    /// <returns>Chi tiết dòng vừa thêm.</returns>
    public async Task<EInvoiceProviderConfigDetailDTO> AddAsync(CreateEInvoiceProviderCommand command, int departmentId = Dept1)
    {
        var response = await Request(departmentId).Service.CreateEInvoiceProvider(command);
        if (!response.Status)
            throw new InvalidOperationException($"Thêm cấu hình thất bại: {response.Message} ({response.Data?.ResultCode})");
        return response.Data.Item!;
    }

    /// <summary>Chi tiết hiện tại.</summary>
    /// <param name="id">Id.</param>
    /// <returns>Chi tiết.</returns>
    public async Task<EInvoiceProviderConfigDetailDTO> DetailAsync(int id) => (await Request().Service.GetById(id)).Data;

    /// <summary>Gieo một hoá đơn.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="configId">Cấu hình dùng.</param>
    /// <param name="status">Trạng thái (1 = Signed).</param>
    /// <param name="number">Số hoá đơn.</param>
    /// <returns>Id.</returns>
    public int SeedInvoice(int hotelId, int? configId, int status = 1, string? number = null)
        => Base.SeedRaw("EInvoice", ("HotelId", hotelId), ("ProviderConfigId", configId), ("Status", status), ("InvoiceNumber", number));

    /// <summary>Gieo một giao dịch tiền.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="rate">Mức thuế dạng chữ của EF SQLite (<c>8.0</c>).</param>
    /// <param name="nature">0 doanh thu, 1 thanh toán.</param>
    /// <param name="page">Trang.</param>
    public void SeedTransaction(int hotelId, string rate, int nature = 0, int page = 1)
        => Base.SeedRaw("Transaction", ("HotelId", hotelId), ("TaxRate", rate), ("Nature", nature), ("Page", page));

    /// <summary>Byte thô của cột <c>ApiSecretEnc</c>.</summary>
    /// <param name="configId">Id.</param>
    /// <returns>Byte hoặc null.</returns>
    public byte[]? RawSecret(int configId) => Blob($"SELECT ApiSecretEnc FROM \"EInvoiceProviderConfig\" WHERE Id = {configId}");

    /// <summary>Byte thô của cột <c>ValueEnc</c> một khoá.</summary>
    /// <param name="configId">Cấu hình.</param>
    /// <param name="keyName">Khoá.</param>
    /// <returns>Byte hoặc null.</returns>
    public byte[]? RawValue(int configId, string keyName)
        => Blob($"SELECT ValueEnc FROM \"EInvoiceProviderConfigValue\" WHERE ProviderConfigId = {configId} AND KeyName = '{keyName}'");

    /// <summary>Bản rõ đọc qua EF (giải mã bằng khoá hiện hành).</summary>
    /// <param name="configId">Id.</param>
    /// <returns>Khoá bí mật và giá trị khoá riêng.</returns>
    public (string? Secret, Dictionary<string, string?> Keys) Decrypted(int configId)
    {
        var departmentId = Base.Count($"SELECT HotelId FROM \"EInvoiceProviderConfig\" WHERE Id = {configId}") == 1 ? Dept1 : Dept2;
        var db = NewDb(departmentId, out _);
        var secret = db.Set<EInvoiceProviderConfig>().AsNoTracking().Single(x => x.Id == configId).ApiSecret;
        var keys = db.Set<EInvoiceProviderConfigValue>().AsNoTracking().Where(x => x.ProviderConfigId == configId).ToDictionary(x => x.KeyName, x => x.Value);
        return (secret, keys);
    }

    /// <summary>Dòng nhật ký theo thứ tự ghi.</summary>
    /// <returns>Cột Action.</returns>
    public List<string> LogLines() => Base.Rows("SELECT Action FROM \"Log\" ORDER BY Id");

    /// <summary>Mọi chữ có thể lộ ra ngoài CSDL nghiệp vụ: nhật ký thao tác, <c>CommandRequest</c> và log kỹ thuật (ILogger, kể cả ngoại lệ) của mọi yêu cầu đã dựng (A-140).</summary>
    /// <returns>Chuỗi ghép.</returns>
    public string AllSideTexts() => string.Join("\n", LogLines()
        .Concat(Base.Rows("SELECT COALESCE(ResultJson, ''), COALESCE(ReasonCode, '') FROM \"CommandRequest\""))
        .Concat(_loggerTexts.SelectMany(texts => texts())));

    /// <summary>Số dòng một bảng.</summary>
    /// <param name="table">Bảng.</param>
    /// <returns>Số dòng.</returns>
    public long Rows(string table) => Base.Count($"SELECT COUNT(*) FROM \"{table}\"");

    /// <summary>Văn bản UTF-8 của một khối byte (để khẳng định không chứa bản rõ).</summary>
    /// <param name="blob">Khối.</param>
    /// <returns>Chuỗi.</returns>
    public static string Text(byte[] blob) => Encoding.UTF8.GetString(blob);

    /// <summary>Dọn dẹp và đặt lại khoá test.</summary>
    public void Dispose()
    {
        RestoreKey();
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        Base.Dispose();
    }

    private ProbeOperationalContext NewDb(int departmentId, out HotelContext hotel)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).Options);
        _owned.Add(db);
        hotel = new HotelContext(new FakeCurrentUserService(departmentId), Base.Users, Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();   // như HotelScopeViolationFilter: phân giải TRƯỚC khi repository / EF cần
        db.Ambient = hotel;
        return db;
    }

    private byte[]? Blob(string sql)
    {
        using var command = Base.Connection.CreateCommand();
        command.CommandText = sql;
        var value = command.ExecuteScalar();
        return value is null or DBNull ? null : (byte[])value;
    }
}
