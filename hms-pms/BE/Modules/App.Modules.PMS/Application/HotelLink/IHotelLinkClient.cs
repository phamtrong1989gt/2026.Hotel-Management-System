namespace App.Modules.PMS.Application.HotelLink;

/// <summary>
/// Bộ gọi Hotel Link DUY NHẤT của phần mềm (R-16-01-15…19). Đăng nhập, giãn cách, thử lại và che dữ liệu nằm bên trong; không ném lỗi ra ngoài (trừ huỷ).
/// </summary>
public interface IHotelLinkClient
{
    Task<HotelLinkResult<HotelLinkRoomList>> GetRoomTypesAsync(HotelLinkCredential credential, CancellationToken ct = default);

    Task<HotelLinkResult<HotelLinkBookingList>> GetBookingsAsync(HotelLinkCredential credential, DateOnly startDate, DateOnly endDate, HotelLinkDateFilter filter, CancellationToken ct = default);

    Task<HotelLinkResult<HotelLinkNothing>> ReadNotificationAsync(HotelLinkCredential credential, IReadOnlyList<string> bookingIds, CancellationToken ct = default);

    Task<HotelLinkResult<HotelLinkInventoryList>> GetInventoryAsync(HotelLinkCredential credential, IReadOnlyList<string> roomIds, DateOnly from, DateOnly to, CancellationToken ct = default);

    Task<HotelLinkResult<HotelLinkNothing>> SaveInventoryAsync(HotelLinkCredential credential, IReadOnlyList<HotelLinkInventoryLine> lines, CancellationToken ct = default);
}
