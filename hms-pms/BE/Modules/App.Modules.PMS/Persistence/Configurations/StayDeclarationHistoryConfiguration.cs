using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="StayDeclarationHistory"/> — bảng <c>dbo.StayDeclarationHistory</c> (DDL: <c>_architecture/sql-table/StayDeclarationHistory.sql</c>), module #37.
/// Không khoá ngoại vật lý (A-60). Bộ lọc / concurrency token theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp — KHÔNG khai ở đây.
/// </summary>
public sealed class StayDeclarationHistoryConfiguration : IEntityTypeConfiguration<StayDeclarationHistory>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ, tên cột <c>[Trigger]</c> (từ khoá T-SQL) và chỉ mục lịch sử theo hồ sơ.
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<StayDeclarationHistory> builder)
    {
        builder.ToTable("StayDeclarationHistory", "dbo");

        builder.Property(x => x.Trigger).HasColumnName("Trigger").IsRequired();
        builder.HasIndex(x => new { x.StayDeclarationId, x.CreatedDate }).HasDatabaseName("IX_StayDeclarationHistory_StayDeclarationId_CreatedDate");
    }
}
