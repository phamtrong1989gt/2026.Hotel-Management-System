using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="TicketPriceEALCheckInItem"/> — mốc giờ lệch của phụ phí đến sớm / về muộn (MOD-04 · F-04-03). Bảng KHÔNG có <c>HotelId</c> nên đây là repository THƯỜNG (không lọc khách sạn):
/// MỌI nơi gọi phải đã nạp tiêu đề cha bằng <see cref="ITicketPriceEALCheckInRepository"/> (có phạm vi) và chỉ đọc / ghi mốc của tiêu đề đó (R-04-03-21). Module giá theo giờ / đặt phòng chỉ đọc qua cùng cách.
/// </summary>
public interface ITicketPriceEALCheckInItemRepository : IEntityBaseRepository<TicketPriceEALCheckInItem>, IRoutedRepository<ITicketPriceEALCheckInItemRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm số mốc (cả hai loại) của từng tiêu đề bằng MỘT câu GROUP BY — nền của chặn xoá tiêu đề (R-04-03-22/46) và điều kiện bật (R-04-03-10).
    /// Tham số: <paramref name="headerIds"/> — Id các tiêu đề ĐÃ kiểm thuộc khách sạn đang mở; <paramref name="ct"/> — token huỷ.
    /// Trả về: «Id tiêu đề → số mốc» chỉ gồm tiêu đề CÓ mốc. Tác dụng phụ: một lần đọc CSDL (trong giao dịch đang mở nếu có), không ghi.
    /// </summary>
    /// <param name="headerIds">Id các tiêu đề cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số mốc theo từng Id tiêu đề có mốc.</returns>
    Task<Dictionary<int, int>> CountByHeaderAsync(IReadOnlyCollection<int> headerIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: gom mốc của MỘT tiêu đề theo loại bằng MỘT câu GROUP BY (số mốc + số giờ nhỏ nhất) — không nạp dòng mốc nào (R88; số đếm tab và cảnh báo thiếu mốc R-04-03-27/31).
    /// Tham số: <paramref name="headerId"/> — Id tiêu đề ĐÃ kiểm thuộc khách sạn đang mở; <paramref name="ct"/> — token huỷ.
    /// Trả về: «loại → (số mốc, giờ nhỏ nhất)» chỉ gồm loại CÓ mốc. Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="headerId">Id tiêu đề.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đếm gom theo loại mốc.</returns>
    Task<Dictionary<ETicketPriceEALCheckInItemType, TicketPriceEALItemTypeSummary>> SummarizeByTypeAsync(int headerId, CancellationToken ct = default);
}
