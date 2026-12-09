using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Tìm người mua (R-09-01-19, 22, 37).</summary>
public class EInvoiceBuyerSearchCommand
{
    /// <summary>Đối tác (1) hoặc Khách (2).</summary>
    [Required(ErrorMessage = "Loại người mua không được để trống")]
    public EInvoiceBuyerSourceType? Kind { get; set; }

    /// <summary>Chuỗi tìm (tên / mã số thuế).</summary>
    [MaxLength(200, ErrorMessage = "Ô tìm tối đa 200 ký tự")]
    public string? Keyword { get; set; }

    /// <summary>Đơn đã chọn (khách gán phòng-đơn đứng trước) — mã cách dấu phẩy.</summary>
    [MaxLength(2000, ErrorMessage = "Danh sách đơn quá dài")]
    public string? ReservationIds { get; set; }
}
