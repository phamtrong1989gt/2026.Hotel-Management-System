using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="ShiftDefinition"/> — bảng <c>dbo.ShiftDefinition</c> (DDL: <c>_architecture/sql-table/ShiftDefinition.sql</c>), do MOD-10 F09 sở hữu (module #25).
/// <para>Không khoá ngoại vật lý (A-60). Cột <c>Order</c> là từ khoá T-SQL — EF tự đặt dấu ngoặc vuông khi sinh câu lệnh. Hai cột giờ là <c>time(0)</c> (giây luôn 0 — <c>CK_ShiftDefinition_Time</c>). Các <c>CK_ShiftDefinition_*</c> nằm ở CSDL (lưới an toàn), KHÔNG khai ở EF.
/// <c>HotelId</c> làm concurrency token + bộ lọc theo khách sạn do <c>OperationalContext.ApplyHotelScope</c> áp CUỐI <c>OnModelCreating</c> — KHÔNG khai ở đây.</para>
/// </summary>
public sealed class ShiftDefinitionConfiguration : IEntityTypeConfiguration<ShiftDefinition>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ, kiểu cột giờ <c>time(0)</c> và hai chỉ mục của DDL: duy nhất THƯỜNG <c>(HotelId, Name)</c> (không lọc IsActive — R-10-09-5) và <c>(HotelId, IsActive, Order, StartTime)</c> cho ô chọn ca của Mở ca.
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<ShiftDefinition> builder)
    {
        builder.ToTable("ShiftDefinition", "dbo");

        builder.Property(x => x.StartTime).HasColumnType("time(0)");
        builder.Property(x => x.EndTime).HasColumnType("time(0)");

        // Khoá lạc quan (R-10-09-16): UPDATE ... WHERE UpdatedDate = <mốc đã nạp> — hai lần lưu đồng thời cùng mốc thì bên sau chạm 0 dòng ⇒ DbUpdateConcurrencyException ⇒ ERR-STATE.
        builder.Property(x => x.UpdatedDate).IsConcurrencyToken();

        builder.HasIndex(x => new { x.HotelId, x.Name }).IsUnique().HasDatabaseName("UX_ShiftDefinition_HotelId_Name");
        builder.HasIndex(x => new { x.HotelId, x.IsActive, x.Order, x.StartTime }).HasDatabaseName("IX_ShiftDefinition_HotelId_IsActive_Order");
    }
}
