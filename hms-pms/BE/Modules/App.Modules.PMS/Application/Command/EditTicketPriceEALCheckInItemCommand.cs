using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh SỬA một mốc giờ lệch: đổi được giờ và bảy giá. Tiêu đề cha và loại mốc CHỈ để đối chiếu — mốc không thuộc tiêu đề đã nêu coi như không tìm thấy (R-04-03-21), loại khác loại đã lưu bị từ chối (R-04-03-14).
/// </summary>
public class EditTicketPriceEALCheckInItemCommand : TicketPriceEALCheckInItemCommandBase
{
    /// <summary>Id mốc cần sửa.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id mốc giờ không hợp lệ")]
    public int Id { get; set; }
}
