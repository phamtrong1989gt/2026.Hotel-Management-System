namespace App.Modules.PMS.Application;

/// <summary>Cầu nối tới <c>IMessageDispatcher</c> của lõi (DEV CHỐT 2, A-147; R-14-04-56, 57) — gọi mạng, KHÔNG được gọi trong giao dịch CSDL.</summary>
public interface INotificationDispatchGateway
{
    /// <summary>
    /// Hàm làm gì: dựng <c>MessageDispatchRequest</c> rồi gửi, quy đổi kết quả. Tham số: yêu cầu, nội dung đã dựng, token huỷ. Trả về: kết quả quy đổi. Tác dụng phụ: lõi ghi lượt gửi của nó.
    /// Ném: ngoại lệ của lõi (tham số sai…) — lỗi hệ thống, người gọi KHÔNG ghi dòng (R-14-04-58).
    /// </summary>
    /// <param name="request">Yêu cầu gửi.</param>
    /// <param name="composed">Nội dung đã dựng (Ready).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả quy đổi.</returns>
    Task<NotificationDispatchOutcome> DispatchAsync(NotificationSendRequest request, NotificationComposeResult composed, CancellationToken ct = default);
}
