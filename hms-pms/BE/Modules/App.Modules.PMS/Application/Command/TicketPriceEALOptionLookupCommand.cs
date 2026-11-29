using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Tham số của bốn ô chọn (loại phòng, nhóm nguồn khách) của module phụ phí — gõ để tìm (R-04-03-2/30).</summary>
public class TicketPriceEALOptionLookupCommand
{
    /// <summary>Từ khoá (trống = không lọc).</summary>
    [MaxLength(100, ErrorMessage = "Từ khoá tối đa 100 ký tự")]
    public string Key { get; set; } = string.Empty;
}
