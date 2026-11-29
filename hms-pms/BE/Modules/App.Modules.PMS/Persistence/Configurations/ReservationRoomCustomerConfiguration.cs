using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>Cấu hình EF của <see cref="ReservationRoomCustomer"/> — bảng <c>dbo.ReservationRoomCustomer</c> (MOD-06 sở hữu; ở module Customer chỉ để đếm).</summary>
public sealed class ReservationRoomCustomerConfiguration : IEntityTypeConfiguration<ReservationRoomCustomer>
{
    /// <summary>Hàm làm gì: khai bảng và hai chỉ mục của DDL. Trả về: không. Tác dụng phụ: cấu hình model EF.</summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<ReservationRoomCustomer> builder)
    {
        builder.ToTable("ReservationRoomCustomer", "dbo");

        builder.HasIndex(x => new { x.ReservationRoomId, x.CustomerId }).HasDatabaseName("IX_ReservationRoomCustomer_ReservationRoomId_CustomerId");
        builder.HasIndex(x => x.CustomerId).HasDatabaseName("IX_ReservationRoomCustomer_CustomerId");
    }
}
