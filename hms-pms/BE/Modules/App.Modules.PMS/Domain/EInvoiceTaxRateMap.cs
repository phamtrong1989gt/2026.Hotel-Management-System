using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Ánh xạ mức thuế suất của giao dịch (phần trăm) sang loại thuế suất của hoá đơn theo khách sạn (MOD-09 · F-09-05, module #33). Duy nhất (<see cref="HotelId"/>, <see cref="TaxRate"/>); xoá CỨNG, không có <c>Status</c> (R-09-05-14).
/// Entity THEO KHÁCH SẠN. Cột theo <c>_architecture/sql-table/EInvoiceTaxRateMap.sql</c>.
/// </summary>
public class EInvoiceTaxRateMap : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10), bất biến (R-09-05-1).</summary>
    public int HotelId { get; set; }

    /// <summary>Mức thuế suất (%), 0..100, tối đa 3 chữ số thập phân; không đổi khi sửa (R-09-05-3, -13).</summary>
    [Precision(5, 3)]
    public decimal TaxRate { get; set; }

    /// <summary>Loại thuế suất (cặp hợp lệ với mức — R-09-05-6).</summary>
    public ETaxRateType TaxRateType { get; set; }

    /// <summary>Ngày tạo (AUD4, A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo — 0 = Hệ thống.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }
}
