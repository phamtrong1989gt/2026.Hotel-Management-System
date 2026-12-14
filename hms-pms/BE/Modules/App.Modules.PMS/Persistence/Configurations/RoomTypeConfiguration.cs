using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="RoomType"/> — bảng <c>dbo.RoomType</c> (DDL: <c>_architecture/sql-table/RoomType.sql</c>). Độ dài cột lấy từ <c>[MaxLength]</c> trên entity; <c>Order</c> là từ khoá SQL nên EF tự đặt trong ngoặc vuông.
/// <para>Không khoá ngoại vật lý (A-60). KHÔNG đặt <c>HasDefaultValue</c> cho <c>Status</c> / <c>GuestNumber</c>: mặc định của DDL (bit 1, int 2) sẽ làm EF bỏ cột khi giá trị là mặc định CLR (<c>false</c> / <c>0</c>) rồi DB điền giá trị khác — mặc định do entity đặt.
/// Các ràng buộc CHECK của DDL (<c>CK_RoomType_Code / Name / GuestNumber / Order</c>) ở CSDL, máy chủ kiểm lại ở dịch vụ. <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.</para>
/// </summary>
public sealed class RoomTypeConfiguration : IEntityTypeConfiguration<RoomType>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và hai chỉ mục duy nhất THƯỜNG <c>(HotelId, Code)</c> / <c>(HotelId, Name)</c> (không lọc Status) — duy nhất vĩnh viễn THEO KHÁCH SẠN, tính cả bản ghi Ngừng sử dụng (DDL <c>UX_RoomType_HotelId_Code</c>, <c>UX_RoomType_HotelId_Name</c>; R-02-04-4/5).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<RoomType> builder)
    {
        builder.ToTable("RoomType", "dbo");

        // DEFAULT (0) của DDL trùng mặc định CLR (false) nên khai được: EF bỏ cột khi false, CSDL điền đúng false (như ReservationRoomPrice.IsManual).
        builder.Property(x => x.IsNonLodging).HasDefaultValue(false);

        builder.HasIndex(x => new { x.HotelId, x.Code }).IsUnique().HasDatabaseName("UX_RoomType_HotelId_Code");
        builder.HasIndex(x => new { x.HotelId, x.Name }).IsUnique().HasDatabaseName("UX_RoomType_HotelId_Name");
        // Khoá lạc quan của lệnh Sửa (A-140 C2, CatalogEditStamp): UPDATE ... WHERE UpdatedDate = <mốc đã nạp> (null ⇒ IS NULL) — người khác ghi chen giữa lúc nạp và lúc lưu ⇒ 0 dòng ⇒ ERR-STATE. Không đổi lược đồ.
        builder.Property(x => x.UpdatedDate).IsConcurrencyToken();
    }
}
