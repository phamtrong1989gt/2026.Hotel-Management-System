using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="Customer"/> — bảng <c>dbo.Customer</c> (DDL: <c>_architecture/sql-table/Customer.sql</c>), MOD-03 · module Customer (#20) sở hữu. Không khoá ngoại vật lý (A-60). Cột <c>tinyint</c> ánh xạ enum <c>byte</c> mặc định của EF.
/// </summary>
public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và năm chỉ mục thường của DDL (so trùng / tìm theo giấy tờ, điện thoại; hồ sơ gộp; đếm tham chiếu hạng khách DC-12; lọc quốc tịch) và <c>UpdatedDate</c> làm mốc đồng thời (R-03-03-32).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customer", "dbo");

        builder.HasIndex(x => new { x.HotelId, x.IdentificationCard }).HasDatabaseName("IX_Customer_HotelId_IdentificationCard");
        builder.HasIndex(x => new { x.HotelId, x.Phone }).HasDatabaseName("IX_Customer_HotelId_Phone");
        builder.HasIndex(x => x.MergedIntoId).HasDatabaseName("IX_Customer_MergedIntoId");
        builder.HasIndex(x => x.GuestClassId).HasDatabaseName("IX_Customer_GuestClassId");   // đếm tham chiếu khi xoá hạng khách (MOD-01, DC-12)
        builder.HasIndex(x => x.NationalityId).HasDatabaseName("IX_Customer_NationalityId");

        // [Rule] Hai người sửa / xoá cùng lúc: UPDATE / DELETE mang mốc cũ trong WHERE ⇒ bên thua nhận DbUpdateConcurrencyException (⇒ ERR-STATE), IdDocRevision không tăng sai (R-03-03-32).
        builder.Property(x => x.UpdatedDate).IsConcurrencyToken();
    }
}
