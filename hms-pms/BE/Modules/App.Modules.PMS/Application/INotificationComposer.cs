namespace App.Modules.PMS.Application;

/// <summary>Bước kiểm + dựng của khung gửi (F-14-04 R-14-07 bước 2…4): mẫu, ẩn danh hoá, đồng ý (nhóm nhắc), địa chỉ, dựng nội dung. KHÔNG ghi, KHÔNG gọi lõi.</summary>
public interface INotificationComposer
{
    /// <summary>Hàm làm gì: kiểm theo thứ tự R-14-04-7 rồi dựng nội dung. Tham số: yêu cầu, token huỷ. Trả về: Ready / Skip (lý do kiểm đầu tiên không đạt) / Fail (thiếu biến bắt buộc). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="request">Yêu cầu gửi.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả kiểm + dựng.</returns>
    Task<NotificationComposeResult> ComposeAsync(NotificationSendRequest request, CancellationToken ct = default);
}
