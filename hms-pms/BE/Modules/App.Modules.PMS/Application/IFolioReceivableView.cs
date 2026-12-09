namespace App.Modules.PMS.Application;

/// <summary>
/// Điểm nối HẸP do Folio (#31, MOD-08) công bố cho Thu công nợ đối tác (#32, F-08-11) — DỊCH VỤ TRONG TIẾN TRÌNH (DEV CHỐT 4, A-115): PartnerReceipt KHÔNG đọc / ghi thẳng <c>Transaction</c>.
/// Mọi hàm chạy trong khách sạn của request (repository có phạm vi H1). Không ghi <c>Transaction</c>.
/// </summary>
public interface IFolioReceivableView
{
    /// <summary>
    /// Hàm làm gì: đọc các giao dịch Receivable (<c>Nature</c> 1, <c>PaymentKind</c> 3) của khách sạn — kể cả dòng đã huỷ (trang 100) và dòng đối ứng — kèm đối tác HIỆN TẠI và mã đặt phòng của đơn.
    /// Tham số: <paramref name="partnerId"/> — chỉ đơn của đối tác này (null = mọi đối tác); <paramref name="ct"/> — token huỷ.
    /// Trả về: các dòng, sắp theo <c>DateSystem</c> rồi <c>Id</c> tăng. Tác dụng phụ: hai lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="partnerId">Đối tác cần đọc, null = tất cả.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng Receivable của khách sạn.</returns>
    Task<IReadOnlyList<FolioReceivableRow>> GetReceivablesAsync(int? partnerId, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đọc ĐÚNG các giao dịch Receivable theo Id (M6 chi tiết phiếu — tối đa 200 dòng phân bổ, R-08-11-27) kèm đối tác và mã đặt phòng của đơn; Id không phải Receivable của khách sạn ⇒ bỏ.
    /// Tham số: <paramref name="transactionIds"/> — Id cần đọc; <paramref name="ct"/> — token huỷ. Trả về: các dòng tìm thấy. Tác dụng phụ: tối đa hai lần đọc CSDL.
    /// </summary>
    /// <param name="transactionIds">Các giao dịch cần đọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng Receivable tìm thấy.</returns>
    Task<IReadOnlyList<FolioReceivableRow>> GetByIdsAsync(IReadOnlyCollection<int> transactionIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: tra đã có giao dịch Payment hiệu lực (chưa huỷ, không ở trang 100) trùng (<c>ServiceId</c>, <c>PaymentRef</c>) ở khách sạn chưa — cảnh báo mềm R-08-11-21.
    /// Tham số: <paramref name="serviceId"/> — dịch vụ; <paramref name="paymentRef"/> — mã tham chiếu đã cắt khoảng trắng; <paramref name="ct"/> — token huỷ. Trả về: true khi trùng.
    /// </summary>
    /// <param name="serviceId">Dịch vụ thanh toán.</param>
    /// <param name="paymentRef">Mã tham chiếu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>true khi đã có giao dịch trùng mã.</returns>
    Task<bool> HasPaymentRefAsync(int serviceId, string paymentRef, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: khoá ĐỘC QUYỀN các hàng Receivable theo <c>Id</c> TĂNG DẦN trong giao dịch đang mở (TX-19 — R-08-11-29) qua <c>IFolioRowLock</c> của Folio.
    /// Tham số: <paramref name="transactionIds"/> — giao dịch cần khoá; <paramref name="timeout"/> — thời hạn chờ; <paramref name="ct"/> — token huỷ. Hết hạn ⇒ <c>FolioLockTimeoutException</c>.
    /// </summary>
    /// <param name="transactionIds">Các giao dịch cần khoá.</param>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất khi đã khoá.</returns>
    Task LockReceivablesAsync(IReadOnlyCollection<int> transactionIds, TimeSpan timeout, CancellationToken ct = default);
}
