using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Tổng hợp thuế của hoá đơn — đúng MỘT dòng mỗi <see cref="ETaxRateType"/> có dòng, ghi CỨNG và ghi lại cùng giao dịch mỗi lần nháp đổi dòng (R-09-01-17; DDL <c>sql-table/EInvoiceTaxSummary.sql</c>). Entity THEO KHÁCH SẠN; không cột kiểm toán.
/// </summary>
public class EInvoiceTaxSummary : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10), bất biến.</summary>
    public int HotelId { get; set; }

    /// <summary>Hoá đơn cha.</summary>
    public int EInvoiceId { get; set; }

    /// <summary>Loại thuế suất.</summary>
    public ETaxRateType TaxRateType { get; set; }

    /// <summary>Tổng thành tiền trước thuế các dòng cùng loại.</summary>
    [Precision(15, 2)]
    public decimal TotalAmountBeforeTax { get; set; }

    /// <summary>Tổng tiền thuế các dòng cùng loại.</summary>
    [Precision(15, 2)]
    public decimal TotalTaxAmount { get; set; }
}
