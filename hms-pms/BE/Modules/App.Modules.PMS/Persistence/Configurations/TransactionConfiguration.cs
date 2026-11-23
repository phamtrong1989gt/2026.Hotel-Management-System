using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="Transaction"/> — bảng <c>dbo.[Transaction]</c> (DDL: <c>_architecture/sql-table/Transaction.sql</c>), do MOD-08 sở hữu; ở module Dịch vụ chỉ đủ để đếm <c>ServiceId</c> (DC-12). Không khoá ngoại vật lý (A-60).
/// Chỉ khai các chỉ mục phục vụ đếm; chỉ mục lọc / bao phủ còn lại do module chủ MOD-08 bổ sung khi sinh. <c>HotelId</c> làm concurrency token + bộ lọc do <c>OperationalContext.ApplyHotelScope</c> — KHÔNG khai ở đây.
/// </summary>
public sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và các chỉ mục dùng để đếm tham chiếu (<c>IX_Transaction_ServiceId</c> — DC-12 của Dịch vụ; <c>IX_Transaction_RoomId</c>; <c>IX_Transaction_ReferentId</c>).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("Transaction", "dbo");

        builder.Property(x => x.BindingCode).IsUnicode(false);   // varchar(50)
        builder.HasIndex(x => x.ServiceId).HasDatabaseName("IX_Transaction_ServiceId");   // đếm tham chiếu khi xoá / đổi thuộc tính khoá của dịch vụ (DC-12)
        builder.HasIndex(x => x.RoomId).HasDatabaseName("IX_Transaction_RoomId");
        builder.HasIndex(x => x.ReferentId).HasDatabaseName("IX_Transaction_ReferentId");
    }
}
