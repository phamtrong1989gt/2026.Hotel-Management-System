namespace App.Modules.PMS.Application;

/// <summary>
/// VW-05 (giao dịch của đơn) mà MOD-08 công bố cho module khác (A-08; A-116 DEV CHỐT 3): dịch vụ TRONG TIẾN TRÌNH, CHỈ ĐỌC — không tạo / sửa / xoá, không lấy khoá ghi, không nhật ký. Chỉ khách sạn của vai trò đang dùng (H1).
/// MOD-13 (khiếu nại) đọc khối Đền bù / Hoàn tiền và danh sách giao dịch để gắn qua giao diện này, KHÔNG đọc bảng <c>Transaction</c> trực tiếp.
/// </summary>
public interface IFolioTransactionView
{
    /// <summary>Số mã tối đa mỗi lần đọc theo danh sách (DC-14).</summary>
    const int MaxIds = 100;

    /// <summary>Số ứng viên tối đa trả về mỗi lần (R88 — danh sách có trần).</summary>
    const int MaxCandidates = 200;

    /// <summary>
    /// Hàm làm gì: đọc các giao dịch theo danh sách mã (đã bỏ trùng, tối đa <see cref="MaxIds"/>; vượt thì chỉ lấy <see cref="MaxIds"/> mã đầu) kèm cờ đã huỷ. Tham số: <paramref name="transactionIds"/> — mã giao dịch; <paramref name="ct"/> — token huỷ.
    /// Trả về: giao dịch CÓ ở khách sạn đang mở (mã của khách sạn khác / không tồn tại không có dòng). Tác dụng phụ: hai lần đọc, không ghi.
    /// </summary>
    /// <param name="transactionIds">Mã giao dịch.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Giao dịch đọc được.</returns>
    Task<IReadOnlyList<FolioTransactionRef>> GetByIdsAsync(IReadOnlyCollection<int> transactionIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: các giao dịch HIỆU LỰC của đơn <paramref name="reservationId"/> đủ điều kiện liên kết theo <paramref name="kind"/> — đền bù: <c>COMPENSATION</c> + <c>Total</c> âm; hoàn tiền: <c>PaymentKind</c> 2 + <c>Total</c> dương + <c>PostMode</c> 1;
    /// cả hai: không ở trang 100, không phải dòng đảo dấu. Sắp <c>DateSystem</c> giảm dần rồi <c>Id</c> giảm dần, tối đa <see cref="MaxCandidates"/>. Việc loại giao dịch đã gắn khiếu nại là của người gọi.
    /// Tham số: <paramref name="reservationId"/> — đơn; <paramref name="kind"/> — loại; <paramref name="ct"/> — token huỷ. Trả về: danh sách (rỗng khi đơn khách sạn khác). Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="kind">Loại giao dịch cần.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ứng viên.</returns>
    Task<IReadOnlyList<FolioTransactionRef>> ListLinkCandidatesAsync(int reservationId, EFolioLinkKind kind, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: (THÊM 2026-12-03 cho hộp chi tiết đơn của MOD-06 — B4, UI-06-01-13) giao dịch THANH TOÁN (<c>Nature</c> 1, mọi <c>PaymentKind</c> 0..3) của MỌI Folio của đơn, kể cả sổ quỹ chung;
    /// dòng đảo dấu (<c>ReferentType</c> 1) KHÔNG trả; giao dịch đã huỷ (trang 100) chỉ trả khi <see cref="FolioPaymentQuery.IncludeCancelled"/> (cờ <c>IsCancelled</c>). Sắp <c>DateSystem</c> giảm dần rồi <c>Id</c> giảm dần;
    /// kèm tổng theo loại của giao dịch hiệu lực và đã thu ròng (không phụ thuộc lọc / trang). Tham số: <paramref name="query"/> — điều kiện; <paramref name="ct"/> — token huỷ.
    /// Trả về: một trang (rỗng khi đơn thuộc khách sạn khác). Tác dụng phụ: MỘT lần đọc chiếu cột hẹp, không ghi.
    /// </summary>
    /// <param name="query">Điều kiện.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang giao dịch thanh toán.</returns>
    Task<FolioPaymentPage> ListPaymentsAsync(FolioPaymentQuery query, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: (THÊM 2026-12-03 cho dải đầu hộp chi tiết đơn của MOD-06 — B3) đã thu ròng, tiền phòng đã ghi và tổng theo PaymentKind của đơn — CÙNG công thức các ô tổng của Folio (R-08-01-13).
    /// Tham số: <paramref name="reservationId"/> — đơn; <paramref name="ct"/> — token huỷ. Trả về: số tổng (0 khi đơn không có giao dịch / thuộc khách sạn khác). Tác dụng phụ: MỘT lần đọc chiếu cột hẹp.
    /// </summary>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số tổng của đơn.</returns>
    Task<FolioMoneyTotals> GetMoneyTotalsAsync(int reservationId, CancellationToken ct = default);
}
