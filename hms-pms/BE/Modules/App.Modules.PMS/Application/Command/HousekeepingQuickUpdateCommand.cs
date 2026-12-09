using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đổi nhanh ở chế độ gọn (POST QuickUpdate — K65 M2; F-05-03 R-05-03-14): ghi chú GIỮ NGUYÊN; giá trị mong đợi = giá trị đang hiện ở hàng.</summary>
public class HousekeepingQuickUpdateCommand
{
    /// <summary>Phòng.</summary>
    [Required(ErrorMessage = "Phòng không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Phòng không hợp lệ")]
    public int? RoomId { get; set; }

    /// <summary>Trạng thái của nút vừa bấm.</summary>
    [Required(ErrorMessage = "Trạng thái buồng phòng không được để trống")]
    public EHousekeepingStatus? HousekeepingStatus { get; set; }

    /// <summary>Giá trị đang hiện ở hàng (R-05-03-14).</summary>
    [Required(ErrorMessage = "Thiếu trạng thái buồng phòng đang hiện")]
    public EHousekeepingStatus? ExpectedHousekeepingStatus { get; set; }
}
