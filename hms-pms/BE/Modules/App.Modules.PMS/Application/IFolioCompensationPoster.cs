namespace App.Modules.PMS.Application;

/// <summary>
/// ĐIỂM NỐI HẸP của Folio (MOD-08) cho ghi đền bù TỪ KHIẾU NẠI (MOD-13 K55; F-13-02 R-13-02-5…19; A-116 DEV CHỐT 2; A-08): lệnh ghi dịch vụ CMD-02 chế độ <c>Normal</c> với dịch vụ gán <c>COMPENSATION</c>,
/// <c>Quantity</c> −1, <c>Price</c> = số tiền đền bù, lý do vào <c>Note</c> — cùng kiểm GATE-09 phần của Folio như «Ghi đền bù» thẳng ở Folio (R-08-02-36…41) NHƯNG KHÔNG kiểm CF-29 (đường từ khiếu nại luôn dùng được, R-13-02-29).
/// <para>Khác <c>IFolioService.PostCompensation</c>: chạy TRONG giao dịch đang mở của người gọi (ghi đền bù + gắn mã vào khiếu nại là MỘT đơn vị nguyên tử — R-13-02-18), KHÔNG tra / lưu <c>CommandRequest</c> (một <c>RequestId</c> một dòng — của khiếu nại),
/// KHÔNG commit riêng. Người gọi lỗi sau khi Folio đã ghi thì ném ngoại lệ để giao dịch hoàn lại cả dòng sổ cái. Module khác KHÔNG ghi bảng <c>Transaction</c> trực tiếp.</para>
/// </summary>
public interface IFolioCompensationPoster
{
    /// <summary>
    /// Hàm làm gì: ghi MỘT giao dịch đền bù vào bill chịu ghi của đơn theo thứ tự khoá TX-05: khoá CHIA SẺ <c>TimeSystem</c> (so ngày mong đợi) → khoá ĐỘC QUYỀN <c>Reservation</c> → dịch vụ gán <c>COMPENSATION</c> → đơn còn phòng-đơn Giữ chỗ / Đang ở
    /// → phòng liên quan thuộc đơn → Folio / trang hợp lệ (Folio chưa đóng sổ) → trần số khách còn nợ của bill DƯỚI khoá → INSERT <c>Transaction</c> + nhật ký <c>PostService</c> của Folio.
    /// Tham số: <paramref name="request"/> — đơn, phòng liên quan, Folio (trống = sổ quỹ chung), trang, số tiền, lý do, ngày mong đợi; <paramref name="ct"/> — token huỷ.
    /// Trả về: kết quả — <c>TransactionId</c> + số dư bill sau ghi khi thành công; ngược lại mã (<c>ERR-INPUT</c> · <c>ERR-DAY</c> · <c>NO_SYSTEM_DATE</c> · <c>BINDING_MISSING</c> · <c>COMPENSATION_CAP</c> · <c>PAGE_INVALID</c> · <c>FOLIO_CLOSED</c> · <c>HOTEL_MISMATCH</c> …)
    /// + thông điệp nguyên văn của Folio; <c>IsStateChange</c> = true khi đơn không còn phòng-đơn Giữ chỗ / Đang ở (người gọi trả <c>ERR-STATE</c>). Tác dụng phụ: khoá hàng tới hết giao dịch của người gọi; khi thành công INSERT <c>Transaction</c> + <c>adm.Log</c>;
    /// chờ khoá quá hạn ⇒ ném <c>FolioLockTimeoutException</c> (người gọi trả <c>ERR-BUSY</c>); đơn / phòng-đơn khách sạn khác ⇒ ném <c>HotelAccessDeniedException</c>.
    /// </summary>
    /// <param name="request">Lệnh ghi đền bù.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả ghi.</returns>
    Task<FolioCompensationOutcome> PostCompensationInTransactionAsync(FolioCompensationRequest request, CancellationToken ct = default);
}
