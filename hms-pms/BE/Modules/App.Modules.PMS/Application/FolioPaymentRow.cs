namespace App.Modules.PMS.Application;

/// <summary>
/// Một giao dịch thanh toán (<c>Nature</c> 1) như VW-05 công bố cho hộp chi tiết đơn (MOD-06 B4): CHỈ ĐỌC, chép từ <c>Transaction</c>.
/// <see cref="Amount"/> là số DƯƠNG theo loại người dùng đã nhập (R-08-03-5: Payment / Deposit / Receivable lưu âm, Refund lưu dương ⇒ ở đây đều dương).
/// </summary>
/// <param name="Id">Mã giao dịch.</param>
/// <param name="FolioReservationRoomId">Folio (trống = sổ quỹ chung MAIN).</param>
/// <param name="UseReservationRoomId">Phòng-đơn phát sinh.</param>
/// <param name="Page">Trang (bill); 100 = đã huỷ.</param>
/// <param name="Kind">PaymentKind (0 Thanh toán · 1 Đặt cọc · 2 Hoàn tiền · 3 Công nợ đối tác).</param>
/// <param name="ServiceName">Phương thức (tên dịch vụ snapshot).</param>
/// <param name="PaymentRef">Mã tham chiếu.</param>
/// <param name="Amount">Số tiền dương theo loại.</param>
/// <param name="Total">Thành tiền CÓ DẤU như sổ (Balance cộng số này).</param>
/// <param name="DateSystem">Ngày hệ thống ghi.</param>
/// <param name="CreatedDate">Giờ ghi.</param>
/// <param name="CreatedUser">Người ghi.</param>
/// <param name="Note">Ghi chú.</param>
/// <param name="IsCancelled">Đã huỷ (trang 100).</param>
public sealed record FolioPaymentRow(
    int Id,
    int? FolioReservationRoomId,
    int? UseReservationRoomId,
    int Page,
    byte Kind,
    string ServiceName,
    string? PaymentRef,
    decimal Amount,
    decimal Total,
    DateTime DateSystem,
    DateTime CreatedDate,
    int CreatedUser,
    string? Note,
    bool IsCancelled);
