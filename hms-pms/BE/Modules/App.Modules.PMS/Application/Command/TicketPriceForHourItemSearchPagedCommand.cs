using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Tìm mốc giờ của MỘT tiêu đề (R-04-02-26).</summary>
public class TicketPriceForHourItemSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Tiêu đề cha — bắt buộc.</summary>
    [Required(ErrorMessage = "Tiêu đề giá giờ không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Tiêu đề giá giờ không hợp lệ")]
    public int? TicketPriceForHourId { get; set; }
}
