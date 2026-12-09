using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Một phòng ở lưới buồng phòng (SearchPaged) và ở hộp M1 (GetById) — F-05-03 R-05-03-13, decisions #1. Chỉ ba cột buồng phòng là của MOD-05; các cột còn lại chỉ đọc.
/// </summary>
public class HousekeepingRoomDTO
{
    /// <summary>Id phòng.</summary>
    public int Id { get; set; }

    /// <summary>Mã phòng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Khu vực.</summary>
    public int ZoneId { get; set; }

    /// <summary>Tên khu vực.</summary>
    public string? ZoneName { get; set; }

    /// <summary>Tầng.</summary>
    public int FloorId { get; set; }

    /// <summary>Tên tầng.</summary>
    public string? FloorName { get; set; }

    /// <summary>Loại phòng.</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Tên loại phòng.</summary>
    public string? RoomTypeName { get; set; }

    /// <summary>Phòng còn sử dụng (lưới chỉ có phòng đang sử dụng).</summary>
    public bool Status { get; set; }

    /// <summary>Trạng thái buồng phòng đang lưu.</summary>
    public EHousekeepingStatus HousekeepingStatus { get; set; }

    /// <summary>Ghi chú buồng phòng.</summary>
    public string? HousekeepingNote { get; set; }

    /// <summary>Mốc cập nhật trạng thái gần nhất (null = chưa từng cập nhật).</summary>
    public DateTime? HousekeepingUpdatedAt { get; set; }

    /// <summary>
    /// Tên các nhãn Ghi chú nâng cao của phòng (chỉ đọc, mọi Type — R-05-03-13); chỉ điền ở GetById.
    /// </summary>
    // R88-OK: danh sách TÊN nhãn tính sẵn để hiển thị (chuỗi), không phải danh sách bản ghi con 1-N có API riêng.
    public List<string> AdvancedNoteNames { get; set; } = [];
}
