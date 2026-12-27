using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Cấu hình EF của <see cref="FolioPageInfo"/> — bảng <c>dbo.FolioPageInfo</c> (DDL <c>_architecture/sql-table/FolioPageInfo.sql</c>); mỗi bill tối đa một dòng.</summary>
public sealed class FolioPageInfoConfiguration : IEntityTypeConfiguration<FolioPageInfo>
{
    /// <summary>Cấu hình bảng và chỉ mục duy nhất theo bill.</summary>
    /// <param name="builder">Bộ dựng kiểu thực thể.</param>
    public void Configure(EntityTypeBuilder<FolioPageInfo> builder)
    {
        builder.ToTable("FolioPageInfo", "dbo");

        builder.HasIndex(x => new { x.HotelId, x.ReservationId, x.FolioReservationRoomId, x.Page }).IsUnique()
            .HasDatabaseName("UX_FolioPageInfo_HotelId_ReservationId_FolioReservationRoomId_Page").HasFilter(null);
    }
}
