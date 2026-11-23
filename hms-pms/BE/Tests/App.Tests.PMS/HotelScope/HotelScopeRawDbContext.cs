using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// DbContext THÔ (KHÔNG phạm vi khách sạn: không bộ lọc truy vấn, không concurrency token <c>HotelId</c>, không kiểm lúc lưu) trên cùng bảng thử. Hai việc: (1) nạp dữ liệu / đọc kiểm chứng kết quả thật sau khi ghi, không qua mã đang được kiểm;
/// (2) chạy <c>HotelScopedRepository</c> TRÊN NỀN KHÔNG CÓ LỚP 1 để test thật sự đo LỚP PHÒNG THỦ THỨ HAI của repository (A-84): trên <see cref="HotelScopeTestDbContext"/> mọi test repository đều được lớp 1 che nên một lỗi ở lớp 2 không làm test nào đỏ.
/// Cài <see cref="IUnitOfWork"/> như <c>OperationalContext</c> vì lớp nền repository ép kiểu context sang <see cref="IUnitOfWork"/>.
/// </summary>
public sealed class HotelScopeRawDbContext : DbContext, IUnitOfWork
{
    /// <summary>Tạo context thô từ tuỳ chọn EF.</summary>
    /// <param name="options">Tuỳ chọn EF.</param>
    public HotelScopeRawDbContext(DbContextOptions<HotelScopeRawDbContext> options) : base(options)
    {
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder) => HotelScopeTestModel.Configure(modelBuilder);

    /// <inheritdoc />
    public async Task<bool> SaveEntitiesAsync(CancellationToken cancellationToken = default)
    {
        await SaveChangesAsync(cancellationToken);
        return true;
    }
}
