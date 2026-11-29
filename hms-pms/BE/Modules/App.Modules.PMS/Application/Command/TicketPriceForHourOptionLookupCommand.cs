using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Từ khoá của ô chọn / ô lọc loại phòng và nhóm nguồn khách.</summary>
public class TicketPriceForHourOptionLookupCommand
{
    /// <summary>Từ khoá (tuỳ chọn).</summary>
    [MaxLength(100, ErrorMessage = "Từ khoá tối đa 100 ký tự")]
    public string Key { get; set; } = string.Empty;
}
