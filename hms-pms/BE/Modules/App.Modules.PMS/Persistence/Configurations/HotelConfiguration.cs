using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="Hotel"/> — bảng <c>dbo.Hotel</c> (DDL: <c>_architecture/sql-table/Hotel.sql</c>). Độ dài cột lấy từ <c>[MaxLength]</c> trên entity; hai cột giờ là <c>varchar(10)</c> (không Unicode) theo DDL; phần trăm mặc định <c>decimal(5,3)</c>.
/// <para>Hotel KHÔNG có <c>HotelId</c> (không phải entity có phạm vi) nên cấu hình này dùng được cả ở <c>OperationalContext</c> lẫn ở <c>HotelLookupDbContext</c> (context RIÊNG của resolver / bộ đếm tham chiếu). Không khoá ngoại vật lý (A-60).
/// KHÔNG đặt <c>HasDefaultValue</c> cho các cột bit / int có DEFAULT ở CSDL: EF sẽ bỏ cột khi giá trị là CLR default rồi CSDL điền mặc định — mặc định do entity / dịch vụ đặt (R-02-01-13).</para>
/// </summary>
public sealed class HotelConfiguration : IEntityTypeConfiguration<Hotel>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ, khoá <c>Id</c> do CSDL cấp (IDENTITY — điều kiện của đường ghi hẹp H1b), ba chỉ mục duy nhất THƯỜNG (không lọc Status) của Mã / Tên / Id đơn vị
    /// (DDL <c>UX_Hotel_Code</c>, <c>UX_Hotel_Name</c>, <c>UX_Hotel_DepartmentMappingId</c> — mỗi đơn vị gắn đúng MỘT khách sạn, chặn mất cô lập), kiểu cột giờ và độ chính xác phần trăm.
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<Hotel> builder)
    {
        builder.ToTable("Hotel", "dbo");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();   // IDENTITY — H1b: Id gán sẵn không bao giờ cấp phép ghi chéo khách sạn

        builder.HasIndex(x => x.Code).IsUnique().HasDatabaseName("UX_Hotel_Code");
        builder.HasIndex(x => x.DepartmentMappingId).IsUnique().HasDatabaseName("UX_Hotel_DepartmentMappingId");
        builder.HasIndex(x => x.Name).IsUnique().HasDatabaseName("UX_Hotel_Name");

        builder.Property(x => x.SettingCheckInTime).HasColumnType("varchar(10)");
        builder.Property(x => x.SettingCheckOutTime).HasColumnType("varchar(10)");
        // Ảnh logo nhúng (cột LogoImage nvarchar(max)): thực thể phụ chia sẻ bảng (table splitting), KHÔNG kéo theo khi đọc cả dòng Hotel — xem Hotel.LogoPart. Quan hệ 1-1 theo cùng Id, không khoá ngoại vật lý (cùng một dòng).
        builder.HasOne(x => x.LogoPart).WithOne().HasForeignKey<HotelLogoImage>(x => x.Id);

        builder.Property(x => x.DefaultServiceCharge).HasPrecision(5, 3);
        builder.Property(x => x.DefaultTaxRate).HasPrecision(5, 3);

        // Khoá lạc quan của lệnh Sửa + ChannelSync (A-140 C2, A-142, CatalogEditStamp): UPDATE ... WHERE UpdatedDate = <mốc đã nạp> (null ⇒ IS NULL) — người khác ghi chen giữa lúc nạp và lúc lưu ⇒ 0 dòng ⇒ ERR-STATE. Không đổi lược đồ.
        builder.Property(x => x.UpdatedDate).IsConcurrencyToken();
    }
}
