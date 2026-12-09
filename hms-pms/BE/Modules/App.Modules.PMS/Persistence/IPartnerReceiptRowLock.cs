namespace App.Modules.PMS.Persistence;

/// <summary>
/// Khoá hàng của TX-19 (F-08-11, R-08-11-29) phần do PartnerReceipt giữ: khoá CHIA SẺ <c>TimeSystem</c> của khách sạn rồi khoá ĐỘC QUYỀN hàng <c>Partner</c> của đối tác nhận phiếu.
/// Khoá Receivable (độc quyền theo <c>Id</c> tăng) đi qua <c>IFolioReceivableView.LockReceivablesAsync</c> của Folio. Cài bởi <see cref="PartnerReceiptRepository"/> (CÙNG thể hiện, CÙNG DbContext của request).
/// Hết hạn chờ ⇒ ném <see cref="FolioLockTimeoutException"/> (dịch vụ trả ERR-BUSY, không lưu RequestId — R-08-11-34).
/// </summary>
public interface IPartnerReceiptRowLock
{
    /// <summary>
    /// Hàm làm gì: khoá CHIA SẺ hàng <c>TimeSystem</c> của khách sạn trong giao dịch đang mở và đọc ngày hệ thống.
    /// Tham số: <paramref name="timeout"/> — thời hạn chờ (CF-31 + 5 giây); <paramref name="ct"/> — token huỷ. Trả về: ngày hệ thống; null khi khách sạn chưa có dòng <c>TimeSystem</c>.
    /// </summary>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngày hệ thống hoặc null.</returns>
    Task<DateTime?> LockSystemDateAsync(TimeSpan timeout, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: khoá ĐỘC QUYỀN hàng <c>Partner</c> (qua bộ lọc khách sạn) trong giao dịch đang mở — hai phiếu cùng đối tác chạy tuần tự (R-08-11-31).
    /// Tham số: <paramref name="partnerId"/> — đối tác; <paramref name="timeout"/> — thời hạn chờ; <paramref name="ct"/> — token huỷ. Trả về: true khi đã khoá được hàng (đối tác còn ở khách sạn này).
    /// </summary>
    /// <param name="partnerId">Đối tác cần khoá.</param>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>true khi đã khoá.</returns>
    Task<bool> LockPartnerAsync(int partnerId, TimeSpan timeout, CancellationToken ct = default);
}
