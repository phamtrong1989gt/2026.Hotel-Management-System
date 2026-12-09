using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="Product"/> — bảng <c>dbo.Product</c> (DDL: <c>_architecture/sql-table/Product.sql</c>), do MOD-02 sở hữu; ở đây chỉ đủ để module MeasureUnit đếm <c>UnitId</c> (luật B1–B2).
/// Không khoá ngoại vật lý (A-60). Độ dài cột lấy từ <c>[MaxLength]</c>, độ chính xác số thập phân từ <c>[Precision]</c> trên entity.
/// </summary>
public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và ba chỉ mục của DDL (duy nhất Mã / Tên theo khách sạn; đếm tham chiếu đơn vị tính DC-12).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Product", "dbo");

        builder.HasIndex(x => new { x.HotelId, x.Code }).IsUnique().HasDatabaseName("UX_Product_HotelId_Code");
        builder.HasIndex(x => new { x.HotelId, x.Name }).IsUnique().HasDatabaseName("UX_Product_HotelId_Name");
        builder.HasIndex(x => x.UnitId).HasDatabaseName("IX_Product_UnitId");   // đếm tham chiếu khi xoá / đổi tên đơn vị tính (MOD-01, DC-12)

        // Khoá lạc quan của Sửa / Đổi giá sản phẩm (A-140 C2 / A-141, dev chốt theo đề xuất reviewer 2026-12-03 — A-142): người khác ghi chen giữa lúc nạp và lúc lưu ⇒ UPDATE / DELETE chạm 0 dòng ⇒ DbUpdateConcurrencyException ⇒ ERR-STATE.
        // EF đưa token này vào WHERE của MỌI UPDATE / DELETE bảng Product — không đổi lược đồ CSDL. Hiện chỉ module Sản phẩm ghi bảng này (Sửa · Đổi giá · Xoá · 3 lô; Nhập Excel chỉ THÊM).
        // LUẬT cho mọi nơi ghi Product về sau: nạp bản theo dõi SAU khi khoá hàng, hoặc bắt DbUpdateConcurrencyException (cùng luật Room decisions #30).
        builder.Property(x => x.UpdatedDate).IsConcurrencyToken();
    }
}
