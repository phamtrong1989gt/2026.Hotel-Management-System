namespace App.Modules.PMS.Application;

/// <summary>
/// KHUNG GỬI CHUNG của MOD-14 (F-14-04 K73; DEV CHỐT 1) — điểm vào cho EV-17 / tự thử lại (#45) và cho gửi theo sự kiện nghiệp vụ của #43 (F-14-02 đợt 2): mỗi lần gọi xử lý MỘT cặp (quy tắc, người nhận)
/// và ghi ĐÚNG MỘT dòng nhật ký (hoặc không ghi gì khi khoá đã có — R-14-04-12). KHÔNG BAO GIỜ gọi trong giao dịch CSDL của nơi khác (gọi lõi qua mạng).
/// </summary>
public interface INotificationSender
{
    /// <summary>
    /// Hàm làm gì: chạy khung gửi (R-14-04-7, 13, 20): Email / SMS giữ khoá phiên theo (HotelId, khoá nguồn) → khoá đã có thì dừng → kiểm + dựng → giao lõi → ghi một dòng; Internal không khoá phiên, không gọi lõi (R-14-04-8).
    /// Tham số: yêu cầu, token huỷ. Trả về: kết quả (Written false khi đã có dòng cùng khoá / đã có dòng nối tiếp). Tác dụng phụ: INSERT NotificationLog; lõi ghi lượt gửi.
    /// Ném: <see cref="TimeoutException"/> khi chờ khoá quá hạn (LOCK_TIMEOUT — sự kiện giao lại); lỗi hệ thống của lõi (không ghi dòng — R-14-04-58).
    /// </summary>
    /// <param name="request">Yêu cầu gửi.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<NotificationSendOutcome> SendAsync(NotificationSendRequest request, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: ghi MỘT dòng Skipped không gửi (KHONG_CO_QUY_TAC, DA_DOI_TRANG_THAI, QUA_HAN… — R-14-04-28, 32, R-14-05-16) với cùng khoá / kiểm trùng như <see cref="SendAsync"/>. Tham số: yêu cầu (Channel / TemplateId được trống theo lý do), mã lý do, có ghi kênh + mẫu không, token huỷ.
    /// Trả về: kết quả. Tác dụng phụ: INSERT NotificationLog.
    /// </summary>
    /// <param name="request">Yêu cầu.</param>
    /// <param name="reasonCode">Mã lý do.</param>
    /// <param name="withRule">Ghi Channel + TemplateId (false với KHONG_CO_QUY_TAC — R-14-04-21).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<NotificationSendOutcome> SkipAsync(NotificationSendRequest request, string reasonCode, bool withRule, CancellationToken ct = default);
}
