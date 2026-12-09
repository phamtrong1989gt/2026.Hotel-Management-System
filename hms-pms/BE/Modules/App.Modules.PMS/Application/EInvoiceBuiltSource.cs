namespace App.Modules.PMS.Application;

/// <summary>Một giao dịch nguồn của dòng gộp (→ <c>EInvoiceItemSource</c>; R-09-01-32).</summary>
/// <param name="TransactionId">Mã giao dịch.</param>
/// <param name="Quantity">Số lượng.</param>
/// <param name="AmountBeforeTax">Trước thuế.</param>
/// <param name="TaxAmount">Thuế.</param>
public sealed record EInvoiceBuiltSource(int TransactionId, decimal Quantity, decimal AmountBeforeTax, decimal TaxAmount);
