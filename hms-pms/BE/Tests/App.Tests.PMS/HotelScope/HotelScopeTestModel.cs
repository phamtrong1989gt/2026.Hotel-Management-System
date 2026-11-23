using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.HotelScope;

/// <summary>Ánh xạ EF của các entity thử — MỘT nơi cho cả context CÓ phạm vi (<see cref="HotelScopeTestDbContext"/>, <see cref="ProbeOperationalContext"/>) lẫn context THÔ không phạm vi (<see cref="HotelScopeRawDbContext"/>, để nạp dữ liệu / đọc kiểm chứng).</summary>
public static class HotelScopeTestModel
{
    /// <summary>Tên bộ lọc xoá mềm của <see cref="TestSoftDeleteEntity"/> (khác bộ lọc «HotelScope»).</summary>
    public const string SoftDeleteFilterKey = "SoftDelete";

    /// <summary>Hàm làm gì: khai khoá + độ dài cột + bộ lọc xoá mềm CÓ TÊN của các entity thử. Tham số: <paramref name="modelBuilder"/> — bộ dựng mô hình.</summary>
    /// <param name="modelBuilder">Bộ dựng mô hình EF.</param>
    public static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TestHotelEntity>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).IsRequired().HasMaxLength(100);
            b.Property(x => x.Amount).HasConversion<double>();   // SQLite không cộng được decimal gốc
        });
        modelBuilder.Entity<TestSharedEntity>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).IsRequired().HasMaxLength(100);
        });
        modelBuilder.Entity<TestSoftDeleteEntity>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).IsRequired().HasMaxLength(100);
            b.HasQueryFilter(SoftDeleteFilterKey, x => !x.IsDeleted);   // bộ lọc CÓ TÊN sẵn có — HotelScope phải cùng tồn tại, không ghi đè
        });
        modelBuilder.Entity<TestHotelMapEntity>(b => b.HasKey(x => x.Id));
        modelBuilder.Entity<TestHotelRoot>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).IsRequired().HasMaxLength(100);
        });
    }
}
