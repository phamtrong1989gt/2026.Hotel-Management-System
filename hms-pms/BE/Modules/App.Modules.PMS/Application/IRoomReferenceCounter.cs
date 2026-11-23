namespace App.Modules.PMS.Application;

/// <summary>
/// Bộ đếm tham chiếu DC-12 của phòng (R-02-05-13/14/15): gom bảy bảng tham chiếu <c>RoomId</c> — MỖI bảng MỘT câu GROUP BY cho cả tập phòng (không N+1). Dùng chung cho Xoá, khoá ô Mã, cảnh báo Ngừng sử dụng, <c>CountReferences</c> / <c>CountReferencesBatch</c>.
/// </summary>
public interface IRoomReferenceCounter
{
    /// <summary>
    /// Hàm làm gì: đếm tham chiếu của các phòng cho trước ở bảy bảng của DC-12, CHỈ trong khách sạn của request (mọi repository có phạm vi; riêng Complaint không có phạm vi nhưng Id phòng đã được dịch vụ kiểm cùng khách sạn).
    /// Tham số: <paramref name="roomIds"/> — các Id phòng; <paramref name="ct"/> — token huỷ. Trả về: kết quả đếm theo bảng. Tác dụng phụ: bảy lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="roomIds">Các Id phòng (đã kiểm cùng khách sạn).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số tham chiếu theo bảng và theo phòng.</returns>
    Task<RoomReferenceCounts> CountAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct = default);
}
