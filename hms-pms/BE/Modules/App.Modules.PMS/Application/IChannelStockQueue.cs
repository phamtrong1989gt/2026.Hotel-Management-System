namespace App.Modules.PMS.Application;

/// <summary>Xếp hàng đẩy lại số phòng cho các thay đổi không phát sự kiện đặt phòng (R-16-04-2): đơn kênh đang giữ chỗ hay vừa nhả chỗ, loại phòng ngừng dùng / dùng lại.
/// Chỉ xếp khi khách sạn bật kênh bán và đang Chạy thật. Gọi SAU khi việc chính đã lưu; lỗi chỉ ghi log, job đối soát soát lại.</summary>
public interface IChannelStockQueue
{
    /// <summary>Các đêm và loại phòng (đã ghép) của từng đơn kênh.</summary>
    Task EnqueueOrdersAsync(IReadOnlyCollection<int> orderIds, CancellationToken ct = default);

    /// <summary>Cả khoảng «Số ngày đẩy trước» của từng loại phòng đã ghép.</summary>
    Task EnqueueRoomTypesAsync(IReadOnlyCollection<int> roomTypeIds, CancellationToken ct = default);
}
