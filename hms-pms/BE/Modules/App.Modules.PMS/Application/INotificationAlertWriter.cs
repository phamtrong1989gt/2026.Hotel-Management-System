namespace App.Modules.PMS.Application;

/// <summary>Ghi cảnh báo vận hành nội bộ qua khung gửi kênh Internal (F-14-06 K73; R-14-06-4, 6, 15).</summary>
public interface INotificationAlertWriter
{
    /// <summary>
    /// Hàm làm gì: chọn quy tắc Internal hoạt động của (khách sạn, loại); không có ⇒ MỘT dòng Skipped KHONG_CO_QUY_TAC; có ⇒ khung gửi Internal (Sent hoặc Failed KHONG_DOC_DUOC_DU_LIEU). Tham số: yêu cầu, token huỷ.
    /// Trả về: kết quả. Tác dụng phụ: INSERT NotificationLog (không adm.Log — R-14-06-26).
    /// </summary>
    /// <param name="request">Cảnh báo.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<NotificationSendOutcome> WriteAsync(NotificationAlertRequest request, CancellationToken ct = default);
}
