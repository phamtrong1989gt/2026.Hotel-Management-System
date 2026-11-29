using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="TicketPriceForHourItem"/> — mốc giờ của giá theo giờ (MOD-04 · F-04-02). Bảng KHÔNG có <c>HotelId</c> nên đây là repository THƯỜNG (không lọc khách sạn):
/// MỌI nơi gọi phải đã nạp tiêu đề cha bằng <see cref="ITicketPriceForHourRepository"/> (có phạm vi) và chỉ đọc / ghi mốc của tiêu đề đó (R-04-02-20).
/// </summary>
public interface ITicketPriceForHourItemRepository : IEntityBaseRepository<TicketPriceForHourItem>, IRoutedRepository<ITicketPriceForHourItemRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm số mốc của từng tiêu đề bằng MỘT câu GROUP BY — nền của chặn xoá tiêu đề (R-04-02-21/47) và điều kiện bật (R-04-02-10).
    /// Tham số: <paramref name="headerIds"/> — Id các tiêu đề ĐÃ kiểm thuộc khách sạn đang mở; <paramref name="ct"/> — token huỷ.
    /// Trả về: «Id tiêu đề → số mốc» chỉ gồm tiêu đề CÓ mốc. Tác dụng phụ: một lần đọc CSDL (trong giao dịch đang mở nếu có), không ghi.
    /// </summary>
    /// <param name="headerIds">Id các tiêu đề cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số mốc theo từng Id tiêu đề có mốc.</returns>
    Task<Dictionary<int, int>> CountByHeaderAsync(IReadOnlyCollection<int> headerIds, CancellationToken ct = default);
}
