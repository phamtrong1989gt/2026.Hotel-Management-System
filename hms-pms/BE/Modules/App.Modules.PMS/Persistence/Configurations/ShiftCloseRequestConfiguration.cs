using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Cấu hình EF của <see cref="ShiftCloseRequest"/> — bảng <c>dbo.ShiftCloseRequest</c> (DDL: <c>_architecture/sql-table/ShiftCloseRequest.sql</c>). Chỉ mục duy nhất LỌC <c>UX_ShiftCloseRequest_ShiftId_Pending</c> (Status = 0): tối đa một yêu cầu chờ mỗi ca (R-10-02-28).</summary>
public sealed class ShiftCloseRequestConfiguration : IEntityTypeConfiguration<ShiftCloseRequest>
{
    /// <summary>Cấu hình bảng, enum tinyint và chỉ mục.</summary>
    /// <param name="builder">Bộ dựng kiểu thực thể.</param>
    public void Configure(EntityTypeBuilder<ShiftCloseRequest> builder)
    {
        builder.ToTable("ShiftCloseRequest", "dbo");

        builder.Property(x => x.Status).HasConversion<byte>();
        builder.Property(x => x.BusinessDate).HasColumnType("date");
        builder.Property(x => x.DecidedBusinessDate).HasColumnType("date");

        // Hai chỉ mục cùng cột ShiftId ⇒ khai theo TÊN (không tên thì EF gộp làm một).
        builder.HasIndex(x => x.ShiftId, "UX_ShiftCloseRequest_ShiftId_Pending").IsUnique().HasFilter("[Status] = 0");
        builder.HasIndex(x => x.ShiftId, "IX_ShiftCloseRequest_ShiftId");
        builder.HasIndex(x => new { x.HotelId, x.Status }).HasDatabaseName("IX_ShiftCloseRequest_HotelId_Status");
    }
}
