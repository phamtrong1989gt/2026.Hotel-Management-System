using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="CommandRequest"/> — bảng <c>dbo.CommandRequest</c> (DDL: <c>_architecture/sql-table/CommandRequest.sql</c>), khoá chính TỔ HỢP (<c>HotelId</c>, <c>RequestId</c>) như <c>HotelServiceBinding</c>.
/// Không khoá ngoại vật lý (A-60). <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class CommandRequestConfiguration : IEntityTypeConfiguration<CommandRequest>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ, khoá chính tổ hợp và kiểu cột theo DDL (<c>varchar</c> cho <c>RequestId</c> / <c>ResultCode</c> / <c>ReasonCode</c>).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<CommandRequest> builder)
    {
        builder.ToTable("CommandRequest", "dbo");

        builder.HasKey(x => new { x.HotelId, x.RequestId }).HasName("PK_CommandRequest");
        builder.Property(x => x.RequestId).HasMaxLength(64).IsUnicode(false);   // varchar(64)
        builder.Property(x => x.ResultCode).HasMaxLength(20).IsUnicode(false);   // varchar(20) — 'OK' | 'ERR-STATE'
        builder.Property(x => x.ReasonCode).HasMaxLength(50).IsUnicode(false);   // varchar(50) NULL
        builder.Property(x => x.ResultJson);                                      // nvarchar(max) NULL
    }
}
