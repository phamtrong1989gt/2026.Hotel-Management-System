using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Một giao dịch Revenue hiệu lực của bill đã chọn — đầu vào THUẦN của <see cref="EInvoiceLineBuilder"/> (đọc từ <c>Transaction</c> + tra cứu VW-07 / VW-10 ở dịch vụ; R-09-01-11…16).
/// </summary>
/// <param name="TransactionId">Mã giao dịch.</param>
/// <param name="Bill">Bill chứa giao dịch.</param>
/// <param name="RoomId">Phòng (mô tả dòng).</param>
/// <param name="RoomCode">Mã phòng.</param>
/// <param name="ServiceId">Dịch vụ.</param>
/// <param name="ServiceName">Tên dịch vụ snapshot.</param>
/// <param name="ServiceCode">Mã dịch vụ (mã hàng — R-09-01-31); null khi không đọc được.</param>
/// <param name="UnitName">Tên đơn vị tính; null ⇒ «Lần».</param>
/// <param name="BillType">BillType (1 = có sản phẩm).</param>
/// <param name="Products">Mô tả sản phẩm «tên x số lượng» (BillType 1).</param>
/// <param name="Quantity">Số lượng.</param>
/// <param name="TaxRate">Thuế suất phần trăm snapshot.</param>
/// <param name="Total">Tổng có dấu.</param>
/// <param name="IsDiscountTrans">Giảm giá toàn đơn.</param>
/// <param name="DateSystem">Ngày hệ thống của giao dịch.</param>
/// <param name="TaxRateType">Loại thuế suất đã tra (null = chưa ánh xạ).</param>
/// <param name="BindingCode">Mã gán dịch vụ lúc ghi (ROOM_DAY = tiền phòng theo ngày).</param>
/// <param name="IsCorrection">Giao dịch sửa / điều chỉnh (không phải dòng tiền phòng gốc).</param>
public sealed record EInvoiceSourceRow(
    int TransactionId,
    EInvoiceBillKey Bill,
    int? RoomId,
    string? RoomCode,
    int ServiceId,
    string ServiceName,
    string? ServiceCode,
    string? UnitName,
    byte BillType,
    IReadOnlyList<string> Products,
    decimal Quantity,
    decimal TaxRate,
    decimal Total,
    bool IsDiscountTrans,
    DateTime DateSystem,
    ETaxRateType? TaxRateType,
    string? BindingCode = null,
    bool IsCorrection = false);
