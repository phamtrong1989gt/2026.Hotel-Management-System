using App.Api.PMS.Persistence;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.NotificationTemplate;

/// <summary>
/// <c>OperationalContext</c> THẬT của host trên SQLite, thêm DUY NHẤT một việc: cột <c>rowversion</c> có giá trị mặc định <c>randomblob(8)</c> (SQLite không tự sinh — dùng đúng hàm của giàn thử lõi).
/// SQLite cũng không đổi giá trị khi UPDATE nên ca «người khác đã sửa» đổi cột bằng SQL thô.
/// </summary>
public sealed class NotificationTemplateTestContext : OperationalContext
{
    /// <summary>Tạo context từ tuỳ chọn của <c>OperationalContext</c>.</summary>
    /// <param name="options">Tuỳ chọn EF (SQLite).</param>
    public NotificationTemplateTestContext(DbContextOptions<OperationalContext> options) : base(options)
    {
    }

    /// <summary>Ngữ cảnh khách sạn đặt tay; null = cách lấy thật.</summary>
    public IHotelContext? Ambient { get; set; }

    /// <inheritdoc />
    protected override IHotelContext? ResolveHotelContext() => Ambient ?? base.ResolveHotelContext();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        SqliteTestContext.ApplySqliteRowVersionDefaults(builder, Database.IsSqlite());
    }
}
