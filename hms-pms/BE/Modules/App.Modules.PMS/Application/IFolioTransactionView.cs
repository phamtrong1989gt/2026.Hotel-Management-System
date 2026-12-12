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

    /// <summary>Số giao dịch tối đa của một lần đọc sổ giao dịch một đơn (danh sách có trần).</summary>
    const int MaxLedger = 5000;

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
    /// Hàm làm gì: (B4 của MOD-06 — tab «Giao dịch» CHỈ XEM của hộp chi tiết đơn) MỌI giao dịch (dịch vụ và thanh toán) của MỌI Folio, mọi trang của một đơn. Dòng đảo dấu của huỷ giao dịch và hai dòng của chia
    /// phiếu (<c>ReferentType</c> 1 / 4) KHÔNG trả (tự triệt tiêu); giao dịch đã huỷ còn lại ở trang 100. Sắp Folio (sổ quỹ chung trước) → trang → ngày hệ thống → Id; tối đa <see cref="MaxLedger"/> + 1 dòng để bên
    /// gọi biết bị cắt. Tham số: <paramref name="reservationId"/> — đơn; <paramref name="ct"/> — token huỷ. Trả về: rỗng khi đơn thuộc khách sạn khác. Tác dụng phụ: MỘT lần đọc, không ghi.
    /// </summary>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Giao dịch của đơn.</returns>
    Task<IReadOnlyList<FolioLedgerRow>> ListLedgerAsync(int reservationId, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: (mục «Tiền» của tab Lịch sử hộp chi tiết đơn) MỌI dòng giao dịch của đơn, KỂ CẢ dòng đảo dấu và dòng đã chia (nhật ký thao tác ghi dưới chúng). Mới nhất trước, tối đa <see cref="MaxLedger"/>.
    /// Tham số: <paramref name="reservationId"/> — đơn; <paramref name="ct"/> — token huỷ. Trả về: rỗng khi đơn thuộc khách sạn khác. Tác dụng phụ: MỘT lần đọc, không ghi.
    /// </summary>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Giao dịch của đơn.</returns>
    Task<IReadOnlyList<FolioLedgerRow>> ListAllAsync(int reservationId, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: (THÊM 2026-12-03 cho dải đầu hộp chi tiết đơn của MOD-06 — B3) đã thu ròng, tiền phòng đã ghi và tổng theo PaymentKind của đơn — CÙNG công thức các ô tổng của Folio (R-08-01-13).
    /// Tham số: <paramref name="reservationId"/> — đơn; <paramref name="ct"/> — token huỷ. Trả về: số tổng (0 khi đơn không có giao dịch / thuộc khách sạn khác). Tác dụng phụ: MỘT lần đọc chiếu cột hẹp.
    /// </summary>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số tổng của đơn.</returns>
    Task<FolioMoneyTotals> GetMoneyTotalsAsync(int reservationId, CancellationToken ct = default);
}
