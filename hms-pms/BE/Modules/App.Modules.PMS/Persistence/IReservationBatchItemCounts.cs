namespace App.Modules.PMS.Persistence;

/// <summary>Đếm dòng theo lô cho tab «Nhật ký thao tác hàng loạt» (R-06-11-39) bằng MỘT truy vấn GROUP BY ở SQL — không nạp mọi dòng của trang lô (review #28 đợt 4, minor 10).</summary>
public interface IReservationBatchItemCounts
{
    /// <summary>
    /// Hàm làm gì: đếm tổng / Đã xử lý / Lỗi theo lô. Tham số: <paramref name="batchIds"/> — Id lô ĐÃ nạp qua repository có phạm vi khách sạn; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển Id lô → (tổng, đã xử lý, lỗi); lô không có dòng thì vắng. Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="batchIds">Id lô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng theo lô.</returns>
    Task<Dictionary<int, (int Total, int Processed, int Errors)>> CountBatchItemsAsync(IReadOnlyCollection<int> batchIds, CancellationToken ct = default);
}
