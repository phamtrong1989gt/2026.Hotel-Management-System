using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt VW-12 (<see cref="IEInvoiceReportView"/>; F-09-06 R-09-06-55; DEV CHỐT 2c của #35). CHỈ ĐỌC, repository có phạm vi khách sạn (H1); ba lần đọc dạng tập (hoá đơn phân trang, bill, tổng thuế).
/// </summary>
public sealed class EInvoiceReportView : IEInvoiceReportView
{
    /// <summary>Mã từ chối khi quá 100 mã đơn (F-09-06 «Ngoại lệ & mã lỗi»).</summary>
    public const string CodeListTooLong = "LIST_TOO_LONG";

    /// <summary>Cỡ trang tối đa của VW-12 [AI-PROPOSED].</summary>
    public const int MaxPageSize = 100;

    private readonly IEInvoiceRepository _invoices;
    private readonly IEInvoiceReservationRepository _invoiceBills;
    private readonly IEInvoiceTaxSummaryRepository _taxSummaries;

    /// <summary>Hàm làm gì: dựng khung nhìn. Tham số: ba repository có phạm vi khách sạn. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="invoices">Hoá đơn.</param>
    /// <param name="invoiceBills">Bill của hoá đơn.</param>
    /// <param name="taxSummaries">Tổng hợp thuế.</param>
    public EInvoiceReportView(IEInvoiceRepository invoices, IEInvoiceReservationRepository invoiceBills, IEInvoiceTaxSummaryRepository taxSummaries)
    {
        _invoices = invoices;
        _invoiceBills = invoiceBills;
        _taxSummaries = taxSummaries;
    }

    /// <inheritdoc />
    public async Task<EInvoiceReportPage> GetPageAsync(EInvoiceReportQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var reservationIds = query.ReservationIds.Distinct().ToList();
        if (reservationIds.Count > EInvoiceReportQuery.MaxReservationIds)
            throw new EInvoiceAbortException(CodeListTooLong, $"Chỉ hỏi tối đa {EInvoiceReportQuery.MaxReservationIds} mã đơn mỗi lần, hãy chia lô");

        List<int>? invoiceIds = null;
        if (reservationIds.Count > 0)
            invoiceIds = (await _invoiceBills.SearchAsync(x => reservationIds.Contains(x.ReservationId), select: x => x.EInvoiceId, cancellationToken: ct)).Distinct().ToList();
        var statuses = query.Statuses.Distinct().ToList();
        var from = query.LegalInvoiceDateFrom;
        var to = query.LegalInvoiceDateTo;
        var pageIndex = Math.Max(query.PageIndex, 1);
        var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);
        var page = await _invoices.SearchPagedAsync(pageIndex, pageSize,
            x => (statuses.Count == 0 || statuses.Contains(x.Status)) && (invoiceIds == null || invoiceIds.Contains(x.Id))
                && (from == null || x.LegalInvoiceDate >= from) && (to == null || x.LegalInvoiceDate <= to),
            q => q.OrderByDescending(x => x.LegalInvoiceDate).ThenByDescending(x => x.Id), cancellationToken: ct);
        var invoices = page.Data ?? [];
        var ids = invoices.Select(x => x.Id).ToList();
        var bills = ids.Count == 0 ? [] : await _invoiceBills.GetAllAsync(x => ids.Contains(x.EInvoiceId), ct);
        var taxes = ids.Count == 0 ? [] : await _taxSummaries.GetAllAsync(x => ids.Contains(x.EInvoiceId), ct);
        return new EInvoiceReportPage
        {
            Total = (int)(page.Total ?? 0), PageIndex = pageIndex, PageSize = pageSize,
            Invoices = invoices.Select(x => new EInvoiceReportInvoiceRow(x.Id, x.HotelId, x.InvoiceType, x.Status, x.InvoiceNumber, x.TemplateNo, x.SeriesSymbol, x.InvoiceDate, x.LegalInvoiceDate,
                x.TotalAmountBeforeTax, x.TotalTaxAmount, x.TotalAmount, x.RelatedInvoiceId, x.RelationType)).ToList(),
            Bills = bills.OrderBy(x => x.EInvoiceId).ThenBy(x => x.Id).Select(x => new EInvoiceReportBillRow(x.EInvoiceId, x.ReservationId, x.FolioReservationRoomId, x.Page, x.IsLocked, x.HotelId)).ToList(),
            Taxes = taxes.OrderBy(x => x.EInvoiceId).ThenBy(x => x.TaxRateType).Select(x => new EInvoiceReportTaxRow(x.EInvoiceId, x.TaxRateType, x.TotalAmountBeforeTax, x.TotalTaxAmount)).ToList(),
        };
    }
}
