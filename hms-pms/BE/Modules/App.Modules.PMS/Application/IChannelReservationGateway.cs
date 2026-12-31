namespace App.Modules.PMS.Application;

/// <summary>
/// CMD-08 — cổng DUY NHẤT để module kênh bán đụng tới đặt phòng (A-08; R-16-07-1, R-06-02-35, R-06-04-32, R-06-08-30). Module Đặt phòng công bố và cài: mọi kiểm tra, sự kiện, nhật ký, khoá chống đặt trùng
/// đi đúng đường tạo / sửa / huỷ sẵn có. Lệnh do hệ thống chạy, không đòi quyền tạo / sửa / huỷ của người dùng. Gọi NGOÀI mọi giao dịch đang mở; mỗi bước một giao dịch riêng.
/// </summary>
public interface IChannelReservationGateway
{
    /// <summary>Các đặt phòng mang mã kênh <paramref name="onlineCode"/> của khách sạn đang mở.</summary>
    Task<List<ChannelReservationGatewayReference>> FindByOnlineCodeAsync(string onlineCode, CancellationToken ct = default);

    /// <summary>Mã đặt phòng của đặt phòng <paramref name="reservationId"/> ở khách sạn đang mở; <c>null</c> = không còn.</summary>
    Task<string?> ReferenceOfAsync(int reservationId, CancellationToken ct = default);

    Task<ChannelReservationGatewayResult> CreateAsync(ChannelReservationGatewayRequest request, CancellationToken ct = default);

    Task<ChannelReservationGatewayResult> ModifyAsync(ChannelReservationGatewayRequest request, CancellationToken ct = default);

    Task<ChannelReservationGatewayResult> CancelAsync(string onlineCode, string version, CancellationToken ct = default);

    /// <summary>«Đã xử lý tay»: gắn mã kênh vào đặt phòng nhân viên chọn (R-16-07-16); đã mang mã KHÁC ⇒ từ chối.</summary>
    Task<ChannelReservationGatewayResult> LinkAsync(string onlineCode, string version, string bookingReference, CancellationToken ct = default);
}
