using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc thẻ Nhật ký nhà cung cấp (M3; F-09-06 R-09-06-21). KHÔNG có <c>HotelId</c> (A-83).</summary>
public class EInvoiceProviderLogSearchCommand : BaseSearchPagedCommand
{
    /// <summary>Một hoá đơn (mở từ menu ⋮ của chi tiết).</summary>
    public int? EInvoiceId { get; set; }

    /// <summary>Số hoá đơn — khớp chứa chuỗi.</summary>
    [MaxLength(20, ErrorMessage = "Số hoá đơn tối đa 20 ký tự")]
    public string? InvoiceNumber { get; set; }

    /// <summary>Hành động 0…8 (trống = Tất cả).</summary>
    public EInvoiceProviderLogAction? Action { get; set; }

    /// <summary>Kết quả: true Thành công · false Lỗi · trống Tất cả.</summary>
    public bool? IsSuccess { get; set; }

    /// <summary>Từ ngày (phần ngày, tính cả).</summary>
    public DateTime? CreatedFrom { get; set; }

    /// <summary>Đến ngày (tính cả).</summary>
    public DateTime? CreatedTo { get; set; }
}
