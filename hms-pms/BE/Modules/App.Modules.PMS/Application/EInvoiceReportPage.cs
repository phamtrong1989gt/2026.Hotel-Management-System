namespace App.Modules.PMS.Application;

/// <summary>Một trang VW-12 (F-09-06 R-09-06-55): hoá đơn của trang + bill + tổng theo loại thuế suất của đúng các hoá đơn đó.</summary>
public sealed class EInvoiceReportPage
{
    /// <summary>Tổng số hoá đơn khớp bộ lọc.</summary>
    public int Total { get; init; }

    /// <summary>Trang.</summary>
    public int PageIndex { get; init; }

    /// <summary>Cỡ trang.</summary>
    public int PageSize { get; init; }

    /// <summary>Hoá đơn.</summary>
    public IReadOnlyList<EInvoiceReportInvoiceRow> Invoices { get; init; } = [];

    /// <summary>Bill của các hoá đơn trong trang.</summary>
    public IReadOnlyList<EInvoiceReportBillRow> Bills { get; init; } = [];

    /// <summary>Tổng theo <c>TaxRateType</c> của các hoá đơn trong trang.</summary>
    public IReadOnlyList<EInvoiceReportTaxRow> Taxes { get; init; } = [];
}
