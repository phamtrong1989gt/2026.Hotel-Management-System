using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Bảng chi tiết phòng M3 (GET GetRoomDetail — F-05-02 R-05-02-25…28). Chỉ đọc; KHÔNG nút Khoá / Mở khoá.</summary>
public class RoomPlanRoomDetailDTO
{
    /// <summary>Id phòng.</summary>
    public int Id { get; set; }

    /// <summary>Mã phòng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Loại phòng.</summary>
    public string? RoomTypeName { get; set; }

    /// <summary>Khu vực.</summary>
    public string? ZoneName { get; set; }

    /// <summary>Tầng.</summary>
    public string? FloorName { get; set; }

    /// <summary>Trạng thái nền.</summary>
    public ERoomPlanStatus Status { get; set; }

    /// <summary>Trạng thái hiển thị.</summary>
    public ERoomPlanDisplayStatus DisplayStatus { get; set; }

    /// <summary>Buồng phòng.</summary>
    public EHousekeepingStatus HousekeepingStatus { get; set; }

    /// <summary>Ghi chú buồng phòng.</summary>
    public string? HousekeepingNote { get; set; }

    /// <summary>Cập nhật lần cuối lúc.</summary>
    public DateTime? HousekeepingUpdatedAt { get; set; }

    /// <summary>Đến hôm nay.</summary>
    public bool ArrivalToday { get; set; }

    /// <summary>Ngoài tập cho thuê (chỉ xem và mở đơn, không cập nhật buồng phòng).</summary>
    public ERoomPlanOutOfSetReason? OutOfSetReason { get; set; }

    // R88-OK: danh sách TÍNH TOÁN (tên nhãn), không phải bản ghi con.
    /// <summary>Tên nhãn Ghi chú nâng cao.</summary>
    public List<string> AdvancedNoteNames { get; set; } = [];

    // R88-OK: tối đa hai phòng-đơn quyết định trạng thái TÍNH tại D (R-05-02-25 (c)), không phải danh sách con của phòng.
    /// <summary>Phòng-đơn quyết định trạng thái (0–2 dòng).</summary>
    public List<RoomPlanDetailReservationDTO> Reservations { get; set; } = [];

    /// <summary>Khoá hiệu lực tại D (nếu có).</summary>
    public RoomPlanBlockSpanDTO? Block { get; set; }
}
