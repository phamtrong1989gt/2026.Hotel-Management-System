namespace App.Modules.PMS.Application;

/// <summary>
/// ĐIỂM NỐI HẸP của Folio (MOD-08) cho ĐẶT CỌC LÚC TẠO ĐƠN của MOD-06 (F-06-02 R-06-02-36…39, dev chốt 2026-12-03; F-08-03 R-08-03-4, 8, 10, 17, 19): Reservation KHÔNG tự ghi bảng <c>Transaction</c> và KHÔNG chép luật K15 —
/// mọi kiểm (dịch vụ, Folio / trang, mã tham chiếu, trùng mã, ca) và lần ghi đi qua CÙNG hàm luật của <c>PostPayment</c> (<c>FolioService.WritePaymentAsync</c>). Chạy TRONG giao dịch đang mở của người gọi (TX-01 tạo đơn):
/// không <c>CommandRequest</c> riêng (idempotent theo <c>RequestId</c> của lệnh tạo đơn), không commit riêng. Người gọi PHẢI ném để hoàn lại cả giao dịch khi kết quả không ghi được (một giao dịch — cọc lỗi thì không tạo đơn).
/// </summary>
public interface IFolioDepositPoster
{
    /// <summary>
    /// Hàm làm gì: danh sách «Phương thức cọc» của form Tạo đơn — dịch vụ ĐANG Sử dụng của khách sạn đang mở thuộc loại <c>Nature</c> Payment, <c>PaymentKind</c> Deposit, loại đang Sử dụng (R-08-03-4), theo Tên;
    /// kèm dịch vụ CHỌN SẴN: dịch vụ gán mã <c>DEPOSIT</c> (HSB, R-02-12-20) nếu còn trong danh sách; không có ⇒ danh sách đúng một mục thì mục đó; còn lại trống (R-06-02-37).
    /// Tham số: <paramref name="ct"/> — token huỷ. Trả về: danh sách + Id chọn sẵn. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách phương thức cọc và dịch vụ chọn sẵn.</returns>
    Task<FolioDepositChoices> GetDepositChoicesAsync(CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: ghi MỘT giao dịch đặt cọc (Kind 1, <c>Total</c> ÂM, sổ quỹ chung — <c>FolioReservationRoomId</c> / <c>UseReservationRoomId</c> trống, trang 1) cho đơn VỪA tạo, theo đúng luật K15, trong giao dịch đang mở của người gọi.
    /// Ca: dịch vụ tiền mặt cần ca MỞ của chính người ghi (khoá CHIA SẺ hàng ca — khoá CUỐI của TX-01, A-146); phương thức khác gắn ca mở nếu có.
    /// Tham số: <paramref name="request"/> — đơn, dịch vụ, số tiền, mã tham chiếu, ngày hệ thống đọc dưới khoá <c>TimeSystem</c> của người gọi; <paramref name="ct"/> — token huỷ.
    /// Trả về: đã ghi (<see cref="FolioDepositOutcome.TransactionId"/>) hoặc bị chặn với mã / câu / ô NGUYÊN VĂN của Folio (<c>BINDING_MISSING</c> · <c>CA_CHUA_MO</c> · <c>CA_CHO_DUYET</c> · <c>WARN_DUP_PAYMENTREF</c> · lỗi ô <c>Amount</c> / <c>PaymentRef</c> · ERR-STATE).
    /// Tác dụng phụ: INSERT <c>Transaction</c> + <c>adm.Log</c> (hành động <c>PostPayment</c>) trong giao dịch của người gọi (KHÔNG <c>CommandRequest</c>, KHÔNG commit riêng). Bị chặn ⇒ chưa ghi gì.
    /// </summary>
    /// <param name="request">Lệnh ghi cọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả ghi.</returns>
    Task<FolioDepositOutcome> PostDepositInTransactionAsync(FolioDepositRequest request, CancellationToken ct = default);
}
