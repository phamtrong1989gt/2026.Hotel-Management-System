using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một phòng của «Chọn tất cả theo bộ lọc» (GET SelectAll — R-05-03-16): Id + mã + trạng thái ĐANG LƯU lúc bấm (làm giá trị mong đợi của lô).</summary>
public class HousekeepingSelectionDTO
{
    /// <summary>Id phòng.</summary>
    public int RoomId { get; set; }

    /// <summary>Mã phòng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Trạng thái buồng phòng đang lưu.</summary>
    public EHousekeepingStatus HousekeepingStatus { get; set; }
}
