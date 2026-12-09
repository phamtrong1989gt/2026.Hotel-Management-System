using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>MỘT phòng của lệnh lô (R-05-03-16): phòng + giá trị hệ thống đã hiện cho phòng đó.</summary>
public class HousekeepingBatchItemCommand
{
    /// <summary>Phòng.</summary>
    [Required(ErrorMessage = "Phòng không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Phòng không hợp lệ")]
    public int? RoomId { get; set; }

    /// <summary>Giá trị mong đợi của phòng (đang hiện lúc chọn / lúc Chọn tất cả).</summary>
    [Required(ErrorMessage = "Thiếu trạng thái buồng phòng đang hiện")]
    public EHousekeepingStatus? ExpectedHousekeepingStatus { get; set; }
}
