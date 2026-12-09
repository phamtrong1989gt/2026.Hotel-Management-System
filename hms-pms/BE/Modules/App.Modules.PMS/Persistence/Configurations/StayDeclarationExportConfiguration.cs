using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="StayDeclarationExport"/> — bảng <c>dbo.StayDeclarationExport</c> (DDL: <c>_architecture/sql-table/StayDeclarationExport.sql</c>), module #37.
/// Không khoá ngoại vật lý (A-60). Bộ lọc / concurrency token theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp — KHÔNG khai ở đây.
/// </summary>
public sealed class StayDeclarationExportConfiguration : IEntityTypeConfiguration<StayDeclarationExport>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ, cột <c>[RowCount]</c> (từ khoá T-SQL) và chỉ mục danh sách lô theo khách sạn.
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<StayDeclarationExport> builder)
    {
        builder.ToTable("StayDeclarationExport", "dbo");

        builder.Property(x => x.RowCount).HasColumnName("RowCount");
        builder.Property(x => x.FormatCode).IsRequired();
        builder.HasIndex(x => new { x.HotelId, x.CreatedDate }).HasDatabaseName("IX_StayDeclarationExport_HotelId_CreatedDate");
    }
}
