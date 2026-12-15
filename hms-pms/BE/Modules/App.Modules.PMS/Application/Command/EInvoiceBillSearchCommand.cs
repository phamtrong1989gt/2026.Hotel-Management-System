using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc bill (M2 / M3 / bill điều chỉnh — R-09-01-6, R-09-01-56, R-09-03-9).</summary>
public class EInvoiceBillSearchCommand : BaseSearchPagedCommand
{
    /// <summary>Mã đặt phòng, cách nhau dấu phẩy / xuống dòng (≤ 50 mã; có thì bỏ lọc ngày).</summary>
    [MaxLength(2000, ErrorMessage = "Danh sách mã đặt phòng quá dài")]
    public string? BookingReferences { get; set; }

    /// <summary>Tìm theo tên đối tác.</summary>
    [MaxLength(200, ErrorMessage = "Ô tìm tối đa 200 ký tự")]
    public string? Keyword { get; set; }

    /// <summary>Số phòng của Folio (chứa).</summary>
    [MaxLength(50, ErrorMessage = "Số phòng tối đa 50 ký tự")]
    public string? Room { get; set; }

    /// <summary>Từ ngày hoàn tất.</summary>
    public DateTime? CompletedFrom { get; set; }

    /// <summary>Đến ngày hoàn tất.</summary>
    public DateTime? CompletedTo { get; set; }

    /// <summary>Đối tác của đơn.</summary>
    public int? PartnerId { get; set; }

    /// <summary>Chỉ bill chưa nằm trong hoá đơn còn hiệu lực (M2).</summary>
    public bool? OnlyUninvoiced { get; set; }

    /// <summary>Hiện bill không đủ điều kiện (mặc định bật — R-09-01-6).</summary>
    public bool? ShowIneligible { get; set; }

    /// <summary>Bill khả dụng của nháp điều chỉnh cho hoá đơn gốc này (R-09-03-9).</summary>
    public int? AdjustmentOf { get; set; }

    /// <summary>Hoá đơn đang sửa (bill của nó / của gốc thay thế không bị coi DA_TRONG_HOA_DON).</summary>
    public int? EditingInvoiceId { get; set; }

    /// <summary>Chọn tất cả bill đủ điều kiện qua mọi trang (≤ 1000 — R-09-01-8).</summary>
    public bool? SelectAll { get; set; }
}
