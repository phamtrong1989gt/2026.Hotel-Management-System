using App.Modules.PMS.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// DbContext RIÊNG, NHỎ của module Hotel dùng cho hai việc mà <c>OperationalContext</c> của request KHÔNG được làm (H1 / README «Ngữ cảnh khách sạn»):
/// (1) <see cref="HotelResolver"/> đọc <c>Hotel.DepartmentMappingId</c> — chạy NGAY TRONG việc phân giải bộ lọc khách sạn nên dùng context của request sẽ lồng bộ lọc vào chính nó (vòng lặp) hoặc «second operation»;
/// (2) <see cref="HotelReferenceCounter"/> đếm tham chiếu DC-12 trên 75 bảng theo <c>HotelId</c> của khách sạn ĐANG SỬA — ngoài bộ lọc phạm vi (PRD Hotel GAP G4), nên KHÔNG đi qua <c>HotelScopedDbContext</c> / <c>IgnoreQueryFilters</c>.
/// <para>KHÔNG kế thừa <c>HotelScopedDbContext</c>; mô hình chỉ có entity <c>Hotel</c> (KHÔNG phải entity có phạm vi) và kiểu kết quả đếm — KHÔNG entity <c>IHotelScoped</c> nào. Tạo qua <c>IDbContextFactory&lt;HotelLookupDbContext&gt;</c> (host đăng ký cùng chuỗi kết nối Operational),
/// mỗi lần dùng một thể hiện riêng rồi bỏ — không dùng chung với request, không theo dõi thay đổi, KHÔNG BAO GIỜ ghi.</para>
/// </summary>
public sealed class HotelLookupDbContext : DbContext
{
    /// <summary>
    /// Hàm làm gì: khởi tạo context từ tuỳ chọn do <c>IDbContextFactory</c> cấp. Tham số: <paramref name="options"/> — tuỳ chọn EF (SQL Server ở host, SQLite trong test).
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="options">Tuỳ chọn EF của context này.</param>
    public HotelLookupDbContext(DbContextOptions<HotelLookupDbContext> options) : base(options)
    {
    }

    /// <summary>
    /// Hàm làm gì: dựng mô hình tối thiểu — bảng <c>dbo.Hotel</c> (qua <see cref="HotelConfiguration"/> dùng chung với <c>OperationalContext</c>) và kiểu dòng kết quả đếm (không khoá, không bảng). Tham số: <paramref name="modelBuilder"/> — bộ dựng mô hình.
    /// Trả về: không. Tác dụng phụ: thêm cấu hình vào <paramref name="modelBuilder"/>.
    /// </summary>
    /// <param name="modelBuilder">Bộ dựng mô hình EF.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new HotelConfiguration());
        modelBuilder.ApplyConfiguration(new HotelLogoImageConfiguration());   // thực thể phụ chia sẻ bảng Hotel (LogoImage) — HotelConfiguration có quan hệ 1-1 tới nó
        modelBuilder.Entity<HotelReferenceCountRow>().HasNoKey().ToView(null);
    }
}
