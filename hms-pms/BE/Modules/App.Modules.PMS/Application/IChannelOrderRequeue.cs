namespace App.Modules.PMS.Application;

/// <summary>
/// Đưa đơn kênh đang «Cần xử lý» về chờ áp khi cấu hình đã đủ (R-16-02-7). Module nhận đơn (#50) cài thật; gọi trong giao dịch của lệnh lưu cấu hình.
/// </summary>
public interface IChannelOrderRequeue
{
    /// <summary>Đơn vướng «chưa ghép loại phòng» mà nay đã ghép đủ.</summary>
    Task RequeueMissingRoomMapAsync(CancellationToken ct = default);

    /// <summary>Đơn vướng «thiếu cấu hình mặc định».</summary>
    Task RequeueMissingDefaultsAsync(CancellationToken ct = default);
}
