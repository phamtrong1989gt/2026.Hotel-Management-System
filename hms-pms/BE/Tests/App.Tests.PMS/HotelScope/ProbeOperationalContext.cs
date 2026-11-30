using App.Api.PMS.Persistence;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// <c>OperationalContext</c> THẬT của host + hai entity thử: đăng ký entity thử TRƯỚC khi chạy <c>OnModelCreating</c> thật, nên <c>ApplyHotelScope</c> đặt ở CUỐI <c>OperationalContext.OnModelCreating</c> áp bộ lọc / concurrency token lên chúng
/// — test thật sự chạy mã của <c>OperationalContext</c> (không nhân bản logic). Khách sạn của request đặt tay qua <see cref="Ambient"/> (context dựng ngoài DI).
/// </summary>
public sealed class ProbeOperationalContext : OperationalContext
{
    /// <summary>Tạo context từ tuỳ chọn của <c>OperationalContext</c>.</summary>
    /// <param name="options">Tuỳ chọn EF (SQLite trong test).</param>
    public ProbeOperationalContext(DbContextOptions<OperationalContext> options) : base(options)
    {
    }

    /// <summary>Ngữ cảnh khách sạn đặt tay; null = dùng cách lấy thật.</summary>
    public IHotelContext? Ambient { get; set; }

    /// <inheritdoc />
    protected override IHotelContext? ResolveHotelContext() => Ambient ?? base.ResolveHotelContext();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder builder)
    {
        HotelScopeTestModel.Configure(builder);
        base.OnModelCreating(builder);
        SqliteTestContext.ApplySqliteRowVersionDefaults(builder, Database.IsSqlite());   // cột rowversion (vd NotificationTemplate) có mặc định randomblob(8) — SQLite không tự sinh (A-107: bộ chuẩn ghi mẫu thông báo)
    }
}
