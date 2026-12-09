using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Giao dịch nguồn của MỘT dòng hoá đơn gộp (MOD-09 · R-09-01-32; DDL <c>sql-table/EInvoiceItemSource.sql</c>) — mỗi giao dịch nguồn một dòng. Entity THEO KHÁCH SẠN; AUD2.
/// Dùng đối chiếu INV-23 lúc ký (R-09-02-4) và bảng kê dòng gộp.
/// </summary>
public class EInvoiceItemSource : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10), bất biến.</summary>
    public int HotelId { get; set; }

    /// <summary>Hoá đơn cha.</summary>
    public int EInvoiceId { get; set; }

    /// <summary>Dòng gộp (<see cref="EInvoiceItem"/>).</summary>
    public int EInvoiceItemId { get; set; }

    /// <summary>Giao dịch Revenue nguồn.</summary>
    public int TransactionId { get; set; }

    /// <summary>Số lượng của giao dịch nguồn.</summary>
    [Precision(10, 3)]
    public decimal Quantity { get; set; }

    /// <summary>Thành tiền trước thuế của giao dịch nguồn (đồng nguyên).</summary>
    [Precision(15, 2)]
    public decimal AmountBeforeTax { get; set; }

    /// <summary>Tiền thuế của giao dịch nguồn.</summary>
    [Precision(15, 2)]
    public decimal TaxAmount { get; set; }

    /// <summary>Thời điểm ghi (UTC+7).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người ghi (0 = Hệ thống).</summary>
    public int CreatedUser { get; set; }
}
