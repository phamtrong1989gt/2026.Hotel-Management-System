using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Mã tham chiếu nhà cung cấp trả cho một hoá đơn (MOD-09; DDL <c>sql-table/EInvoiceProviderRef.sql</c>) — bảng DÙNG CHUNG: CHỈ model + EF + repository (B2).
/// Duy nhất theo (<see cref="EInvoiceId"/>, <see cref="RefKey"/>); CHỈ ghi thêm — ghi lại cùng giá trị thì bỏ qua, khác giá trị thì từ chối (R-09-02-32).
/// </summary>
public class EInvoiceProviderRef : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10), bất biến.</summary>
    public int HotelId { get; set; }

    /// <summary>Hoá đơn đang phát hành.</summary>
    public int EInvoiceId { get; set; }

    /// <summary>Tên mã do bộ chuyển đổi đặt.</summary>
    [MaxLength(50)]
    public string RefKey { get; set; } = string.Empty;

    /// <summary>Giá trị mã (ghi một lần).</summary>
    [MaxLength(500)]
    public string RefValue { get; set; } = string.Empty;

    /// <summary>Thời điểm ghi (UTC+7).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người bấm nút dẫn tới lệnh (0 = Hệ thống).</summary>
    public int CreatedUser { get; set; }
}
