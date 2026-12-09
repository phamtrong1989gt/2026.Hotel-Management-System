using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Tổng theo loại thuế suất của hoá đơn ở VW-12 (F-09-06 R-09-06-55) — khách sạn suy qua <c>EInvoiceId</c> (không thêm cột HotelId).</summary>
/// <param name="EInvoiceId">Hoá đơn.</param>
/// <param name="TaxRateType">Loại thuế suất.</param>
/// <param name="TotalAmountBeforeTax">Tổng trước thuế.</param>
/// <param name="TotalTaxAmount">Tổng thuế.</param>
public sealed record EInvoiceReportTaxRow(int EInvoiceId, ETaxRateType TaxRateType, decimal TotalAmountBeforeTax, decimal TotalTaxAmount);
