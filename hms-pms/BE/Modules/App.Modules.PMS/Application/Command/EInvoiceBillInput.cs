using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Một bill được chọn (đơn, Folio, trang).</summary>
public class EInvoiceBillInput
{
    /// <summary>Đơn.</summary>
    [Required(ErrorMessage = "Đơn không được để trống")]
    public int? ReservationId { get; set; }

    /// <summary>Folio (trống = sổ quỹ chung).</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang 1…99.</summary>
    [Required(ErrorMessage = "Trang không được để trống")]
    [Range(1, 99, ErrorMessage = "Trang từ 1 đến 99")]
    public int? Page { get; set; }
}
