namespace App.Modules.PMS.Application;

/// <summary>
/// Một giao dịch như VW-05 công bố cho module khác (MOD-13 khối Đền bù / Hoàn tiền, danh sách để gắn; R-13-02-23 / 30, R-13-03-23 / 24): CHỈ ĐỌC, chép từ <c>Transaction</c>.
/// <see cref="IsCancelled"/> = giao dịch đã huỷ (ở trang 100 và có giao dịch đảo dấu trỏ về) hoặc chính là giao dịch đảo dấu — KHÔNG nhận biết bằng <c>PostMode</c> (R-13-02-20).
/// </summary>
/// <param name="Id">Mã giao dịch.</param>
/// <param name="HotelId">Khách sạn.</param>
/// <param name="ReservationId">Đơn.</param>
/// <param name="UseReservationRoomId">Phòng-đơn phát sinh.</param>
/// <param name="FolioReservationRoomId">Folio (trống = sổ quỹ chung).</param>
/// <param name="ServiceName">Tên dịch vụ (snapshot).</param>
/// <param name="BindingCode">Mã gán đã chép lúc ghi (DC-05).</param>
/// <param name="PaymentKind">Loại thanh toán (Refund = 2; trống với Revenue).</param>
/// <param name="PostMode">Chế độ ghi (0 Normal · 1 Adjustment).</param>
/// <param name="Page">Trang (bill); 100 = đã huỷ.</param>
/// <param name="Total">Thành tiền (đền bù âm).</param>
/// <param name="DateSystem">Ngày hệ thống ghi.</param>
/// <param name="Note">Ghi chú / lý do.</param>
/// <param name="CreatedUser">Người ghi.</param>
/// <param name="IsCancelled">Đã huỷ (hoặc là dòng đảo dấu).</param>
public sealed record FolioTransactionRef(
    int Id,
    int HotelId,
    int ReservationId,
    int? UseReservationRoomId,
    int? FolioReservationRoomId,
    string ServiceName,
    string? BindingCode,
    byte? PaymentKind,
    byte? PostMode,
    int Page,
    decimal Total,
    DateTime DateSystem,
    string? Note,
    int CreatedUser,
    bool IsCancelled);
