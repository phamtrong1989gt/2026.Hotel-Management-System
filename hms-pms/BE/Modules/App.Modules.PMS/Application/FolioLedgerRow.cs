namespace App.Modules.PMS.Application;

/// <summary>Một giao dịch (dịch vụ hoặc thanh toán) của đơn như VW-05 công bố cho tab «Giao dịch» của hộp chi tiết đơn (MOD-06 B4): CHỈ ĐỌC, chép từ <c>Transaction</c>, số tiền CÓ DẤU như sổ.</summary>
/// <param name="Id">Mã giao dịch.</param>
/// <param name="FolioReservationRoomId">Folio (trống = sổ quỹ chung MAIN).</param>
/// <param name="UseReservationRoomId">Phòng-đơn được đính khoản tiền (trống = chưa gắn phòng).</param>
/// <param name="Page">Trang (bill); 100 = đã huỷ.</param>
/// <param name="Nature">0 dịch vụ · 1 thanh toán.</param>
/// <param name="PaymentKind">0 Thanh toán · 1 Đặt cọc · 2 Hoàn tiền · 3 Công nợ đối tác (trống với dịch vụ).</param>
/// <param name="ServiceName">Tên dịch vụ / phương thức đã chép lúc ghi.</param>
/// <param name="PaymentRef">Mã tham chiếu.</param>
/// <param name="Quantity">Số lượng.</param>
/// <param name="Price">Đơn giá.</param>
/// <param name="Discount">Chiết khấu thực áp dụng.</param>
/// <param name="TaxFee">Phí phục vụ + thuế.</param>
/// <param name="Total">Thành tiền có dấu.</param>
/// <param name="DateSystem">Ngày hệ thống ghi.</param>
/// <param name="CreatedDate">Giờ ghi.</param>
/// <param name="CreatedUser">Người ghi.</param>
/// <param name="Note">Ghi chú.</param>
/// <param name="TaxRate">Thuế suất (%) đã chép lúc ghi (0 với thanh toán) — tab «Giao dịch» của đơn chỉ ghi phần trăm (dev 2026-12-25).</param>
/// <param name="ServiceRate">Tỷ lệ phí phục vụ (%) đã chép lúc ghi (0 với thanh toán).</param>
public sealed record FolioLedgerRow(
    int Id,
    int? FolioReservationRoomId,
    int? UseReservationRoomId,
    int Page,
    byte Nature,
    byte? PaymentKind,
    string ServiceName,
    string? PaymentRef,
    decimal Quantity,
    decimal Price,
    decimal Discount,
    decimal TaxFee,
    decimal Total,
    DateTime DateSystem,
    DateTime CreatedDate,
    int CreatedUser,
    string? Note,
    decimal TaxRate,
    decimal ServiceRate);
