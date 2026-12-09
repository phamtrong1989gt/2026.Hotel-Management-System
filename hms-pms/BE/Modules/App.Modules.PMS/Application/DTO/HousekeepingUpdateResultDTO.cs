using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Kết quả của Update / QuickUpdate (K65 M1 / M2 — F-05-03 R-05-03-8…14): mã kết quả + ba cột buồng phòng SAU lệnh (để hàng / hộp hiện ngay). Trên phản hồi lỗi ERR-STATE / ERR-BUSY / ROOM_INACTIVE vẫn kèm mã ở <see cref="ResultCode"/>.
/// </summary>
public class HousekeepingUpdateResultDTO
{
    /// <summary>Phòng.</summary>
    public int RoomId { get; set; }

    /// <summary>OK · NO_CHANGE · ERR-STATE · ERR-BUSY · ROOM_INACTIVE.</summary>
    public string ResultCode { get; set; } = HousekeepingRules.CodeOk;

    /// <summary>Trạng thái buồng phòng đang lưu sau lệnh (ERR-STATE: giá trị mới của người khác — để nạp lại hàng).</summary>
    public EHousekeepingStatus? HousekeepingStatus { get; set; }

    /// <summary>Ghi chú đang lưu sau lệnh.</summary>
    public string? HousekeepingNote { get; set; }

    /// <summary>Mốc cập nhật trạng thái sau lệnh.</summary>
    public DateTime? HousekeepingUpdatedAt { get; set; }
}
