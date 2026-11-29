using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh sửa mốc giờ. <c>TicketPriceForHourId</c> chỉ để đối chiếu: mốc không thuộc tiêu đề đã nêu coi như không tìm thấy (R-04-02-20).</summary>
public class EditTicketPriceForHourItemCommand : TicketPriceForHourItemCommandBase
{
    /// <summary>Id mốc.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id mốc giờ không hợp lệ")]
    public int Id { get; set; }
}
