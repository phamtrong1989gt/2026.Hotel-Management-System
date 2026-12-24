using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IHotelRepository"/> trên database Operational (<see cref="RoutedEntityRepository{T, TRepo}"/> — gắn vai trò + route qua <c>AddRoutedRepository</c>). Hotel không có phạm vi khách sạn nên dùng lớp nền thường.
/// Phụ thuộc: <see cref="DbContext"/> của vai trò Operational (<c>OperationalContext</c>), <see cref="IMemoryCache"/>.
/// </summary>
public class HotelRepository : RoutedEntityRepository<Hotel, IHotelRepository>, IHotelRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    public HotelRepository(DbContext context, IMemoryCache cache) : base(context, cache)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Dùng <c>CountByKeyAsync</c> của lõi (một câu GROUP BY, không nạp dòng vào bộ nhớ); cột <c>Status</c> là bit NOT NULL nên khoá không NULL.</remarks>
    public Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<Hotel, bool>> predicate, CancellationToken ct = default)
        => _context.Set<Hotel>().Where(predicate).CountByKeyAsync(x => x.Status, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] Truy vấn trên thực thể phụ chia sẻ bảng <see cref="HotelLogoImage"/>, CHIẾU đúng cột ảnh, không theo dõi — không kéo cột nào khác.</remarks>
    public Task<string?> GetLogoImageAsync(int hotelId, CancellationToken ct = default)
        => _context.Set<HotelLogoImage>().AsNoTracking().Where(x => x.Id == hotelId).Select(x => x.Image).FirstOrDefaultAsync(ct);

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Khách sạn mới (chưa theo dõi / Added): gắn thực thể phụ để cùng câu INSERT. Khách sạn đã theo dõi: nếu thực thể phụ chưa nạp thì <c>Attach</c> (khoá = <c>Hotel.Id</c>) rồi đánh dấu CHỈ cột ảnh đổi — KHÔNG đọc ảnh cũ để ghi đè.
    /// </remarks>
    public void SetLogoImage(Hotel hotel, string? image)
    {
        var entry = _context.Entry(hotel);
        if (entry.State is EntityState.Detached or EntityState.Added)
        {
            if (image is not null) hotel.LogoPart = new HotelLogoImage { Id = hotel.Id, Image = image };
            return;
        }

        var part = hotel.LogoPart;
        if (part is null)
        {
            part = new HotelLogoImage { Id = hotel.Id, Image = image };
            _context.Attach(part);
            hotel.LogoPart = part;
        }
        part.Image = image;
        _context.Entry(part).Property(x => x.Image).IsModified = true;
    }
}
