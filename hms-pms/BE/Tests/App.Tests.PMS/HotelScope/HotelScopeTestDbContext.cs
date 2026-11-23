using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// DbContext SQLite cho test H1: kế thừa ĐÚNG lớp nền <see cref="HotelScopedDbContext"/> mà <c>OperationalContext</c> kế thừa (cùng bộ lọc truy vấn / concurrency token / kiểm lúc lưu — không nhân bản logic), kèm <see cref="IUnitOfWork"/> + <see cref="IDbContext"/>
/// (như <c>OperationalContext</c>; lớp nền repository ép kiểu context sang <see cref="IUnitOfWork"/>, <c>BatchActionExecutor</c> nhận <see cref="IDbContext"/>).
/// Khách sạn của request lấy như thật qua <c>IHttpContextAccessor</c> khi chạy trong DI (xem <c>HotelScopedDbContextTests</c>); với context dựng tay thì đặt <see cref="Ambient"/>.
/// </summary>
public sealed class HotelScopeTestDbContext : HotelScopedDbContext, IUnitOfWork, IDbContext
{
    /// <summary>Tạo context từ tuỳ chọn (kết nối SQLite do <see cref="HotelScopeRig"/> giữ). Chỉ nhận options — chạy được trong pool như <c>OperationalContext</c>.</summary>
    /// <param name="options">Tuỳ chọn EF.</param>
    public HotelScopeTestDbContext(DbContextOptions<HotelScopeTestDbContext> options) : base(options)
    {
    }

    /// <summary>Ngữ cảnh khách sạn đặt tay cho context dựng ngoài DI (ưu tiên hơn cách lấy qua <c>IHttpContextAccessor</c>); null = dùng cách lấy thật.</summary>
    public IHotelContext? Ambient { get; set; }

    /// <inheritdoc />
    protected override IHotelContext? ResolveHotelContext() => Ambient ?? base.ResolveHotelContext();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        HotelScopeTestModel.Configure(modelBuilder);
        ApplyHotelScope(modelBuilder);
    }

    /// <inheritdoc />
    public async Task<bool> SaveEntitiesAsync(CancellationToken cancellationToken = default)
    {
        await SaveChangesAsync(cancellationToken);
        return true;
    }
}
