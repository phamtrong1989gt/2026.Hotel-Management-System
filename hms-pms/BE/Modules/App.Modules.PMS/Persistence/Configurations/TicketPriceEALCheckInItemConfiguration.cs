using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.PMS.Persistence.Configurations;

/// <summary>
/// Cấu hình EF của <see cref="TicketPriceEALCheckInItem"/> — bảng <c>dbo.TicketPriceEALCheckInItem</c> (DDL: <c>_architecture/sql-table/TicketPriceEALCheckInItem.sql</c>). Không khoá ngoại vật lý (A-60), không navigation; độ chính xác cột giá lấy từ <c>[Precision]</c> trên entity.
/// Bảng không có <c>HotelId</c> nên KHÔNG có bộ lọc khách sạn: nơi dùng phải nối qua tiêu đề cha (R-04-03-21).
/// </summary>
public sealed class TicketPriceEALCheckInItemConfiguration : IEntityTypeConfiguration<TicketPriceEALCheckInItem>
{
    /// <summary>
    /// Hàm làm gì: khai tên bảng + lược đồ và chỉ mục duy nhất <c>(TicketPriceEALCheckInId, Type, Hour)</c> — trọng tài cuối của luật không trùng mốc (R-04-03-16).
    /// Tham số: <paramref name="builder"/> — bộ dựng thực thể. Trả về: không. Tác dụng phụ: cấu hình model EF.
    /// </summary>
    /// <param name="builder">Bộ dựng cấu hình thực thể.</param>
    public void Configure(EntityTypeBuilder<TicketPriceEALCheckInItem> builder)
    {
        builder.ToTable("TicketPriceEALCheckInItem", "dbo");

        builder.HasIndex(x => new { x.TicketPriceEALCheckInId, x.Type, x.Hour }).IsUnique().HasDatabaseName("UX_TicketPriceEALCheckInItem_TicketPriceEALCheckInId_Type_Hour");
    }
}
