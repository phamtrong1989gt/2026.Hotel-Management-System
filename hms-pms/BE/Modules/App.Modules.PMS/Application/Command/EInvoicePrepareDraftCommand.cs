using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Dựng thử nháp (thao tác con K37 — CHỈ ĐỌC, không RequestId).</summary>
public class EInvoicePrepareDraftCommand
{
    /// <summary>Bill đã chọn.</summary>
    [Required(ErrorMessage = "Hãy chọn ít nhất một bill")]
    public List<EInvoiceBillInput>? Bills { get; set; }

    /// <summary>Gộp dòng.</summary>
    public bool? LinesMerged { get; set; }

    /// <summary>Gom tiền phòng theo đêm liền nhau (trống = bật — quyết định #37).</summary>
    public bool? RoomNightsGrouped { get; set; }

    /// <summary>Hoá đơn đang sửa (nháp / nháp thay thế) — bill của nó không bị coi là đã nằm trong hoá đơn khác.</summary>
    public int? EditingInvoiceId { get; set; }
}
