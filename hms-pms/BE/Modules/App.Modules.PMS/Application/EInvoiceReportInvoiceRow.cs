using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Cột hoá đơn của VW-12 (F-09-06 R-09-06-55) — đúng 14 cột công bố; KHÔNG người mua, bằng chữ, môi trường.</summary>
/// <param name="Id">Mã hoá đơn.</param>
/// <param name="HotelId">Khách sạn.</param>
/// <param name="InvoiceType">Loại hoá đơn (<see cref="EInvoiceType"/>, lưu byte).</param>
/// <param name="Status">Trạng thái.</param>
/// <param name="InvoiceNumber">Số hoá đơn.</param>
/// <param name="TemplateNo">Mẫu số.</param>
/// <param name="SeriesSymbol">Ký hiệu.</param>
/// <param name="InvoiceDate">Ngày hoá đơn.</param>
/// <param name="LegalInvoiceDate">Ngày lập pháp lý.</param>
/// <param name="TotalAmountBeforeTax">Tổng trước thuế.</param>
/// <param name="TotalTaxAmount">Tổng thuế.</param>
/// <param name="TotalAmount">Tổng tiền.</param>
/// <param name="RelatedInvoiceId">Hoá đơn gốc (điều chỉnh / thay thế).</param>
/// <param name="RelationType">Loại quan hệ (lưu byte).</param>
public sealed record EInvoiceReportInvoiceRow(
    int Id, int HotelId, byte InvoiceType, EInvoiceStatus Status, string? InvoiceNumber, string? TemplateNo, string? SeriesSymbol, DateTime InvoiceDate, DateOnly? LegalInvoiceDate,
    decimal TotalAmountBeforeTax, decimal TotalTaxAmount, decimal TotalAmount, int? RelatedInvoiceId, byte? RelationType);
