using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Dòng hoá đơn điện tử (MOD-09 · F-09-01…03; DDL <c>sql-table/EInvoiceItem.sql</c>). Entity THEO KHÁCH SẠN (<see cref="IHotelScoped"/>, A-84); AUD2 (chỉ <c>CreatedDate</c> / <c>CreatedUser</c>).
/// Dựng từ giao dịch Revenue của bill (R-09-01-11…16, 32); ở nháp chỉ sửa <see cref="Description"/> / <see cref="ItemCode"/> / <see cref="Unit"/> (R-09-01-38); từ Signed bất biến trừ <see cref="TaxRateType"/> ghi cứng lúc ký (R-09-02-7).
/// </summary>
public class EInvoiceItem : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10), bằng khách sạn của hoá đơn, bất biến.</summary>
    public int HotelId { get; set; }

    /// <summary>Hoá đơn cha (<see cref="EInvoice"/>; không khoá ngoại vật lý).</summary>
    public int EInvoiceId { get; set; }

    /// <summary>Số dòng từ 1 theo (ReservationId, Folio sổ quỹ chung trước, Page, DateSystem, mã giao dịch) — R-09-01-11.</summary>
    public int LineNo { get; set; }

    /// <summary>Mô tả dòng (≤ 500, cắt khi dựng).</summary>
    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    /// <summary>Mã hàng chụp từ <c>Service.Code</c> (R-09-01-31).</summary>
    [MaxLength(50)]
    public string? ItemCode { get; set; }

    /// <summary>Đơn vị tính (mặc định tên đơn vị của dịch vụ, không đọc được thì «Lần»).</summary>
    [MaxLength(50)]
    public string Unit { get; set; } = string.Empty;

    /// <summary>Số lượng (dòng gộp = tổng nguồn).</summary>
    [Precision(10, 3)]
    public decimal Quantity { get; set; }

    /// <summary>Đơn giá hiển thị = <see cref="AmountBeforeTax"/> / <see cref="Quantity"/> làm tròn 2 chữ số.</summary>
    [Precision(15, 2)]
    public decimal UnitPrice { get; set; }

    /// <summary>Thành tiền trước thuế (đồng nguyên, R-09-01-13).</summary>
    [Precision(15, 2)]
    public decimal AmountBeforeTax { get; set; }

    /// <summary>Loại thuế suất tra từ <see cref="EInvoiceTaxRateMap"/> (R-09-01-16).</summary>
    public ETaxRateType TaxRateType { get; set; }

    /// <summary>Tiền thuế (đồng nguyên).</summary>
    [Precision(15, 2)]
    public decimal TaxAmount { get; set; }

    /// <summary>Giao dịch nguồn của dòng không gộp (trống ở dòng gộp — nguồn ở <see cref="EInvoiceItemSource"/>).</summary>
    public int? TransactionId { get; set; }

    /// <summary>Dòng sản phẩm của giao dịch — LUÔN trống ở giai đoạn 1.</summary>
    public int? TransactionItemId { get; set; }

    /// <summary>Dòng giảm giá toàn đơn (chép <c>IsDiscountTrans</c>; false ở dòng gộp — R-09-01-15).</summary>
    public bool IsDiscountLine { get; set; }

    /// <summary>Thời điểm ghi (UTC+7).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người ghi (0 = Hệ thống).</summary>
    public int CreatedUser { get; set; }
}
