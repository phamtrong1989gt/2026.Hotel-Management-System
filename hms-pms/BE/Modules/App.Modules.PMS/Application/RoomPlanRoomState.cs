using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Kết quả TÍNH của một phòng tại ngày hệ thống D (MOD-05 · R-05-01-4…13, 33, 34; R-05-02-5…9, 19…21) — do <see cref="RoomPlanRules.Evaluate"/> dựng, KHÔNG lưu (A-45).
/// </summary>
public sealed class RoomPlanRoomState
{
    /// <summary>Phòng.</summary>
    public required Room Room { get; init; }

    /// <summary>Trạng thái nền.</summary>
    public ERoomPlanStatus Status { get; init; }

    /// <summary>Trạng thái hiển thị (9 giá trị).</summary>
    public ERoomPlanDisplayStatus DisplayStatus { get; init; }

    /// <summary>Khoá hiệu lực tại D (null khi không Hỏng).</summary>
    public RoomBlock? Block { get; init; }

    /// <summary>Khoá hiệu lực tại D đang quá hạn dự kiến.</summary>
    public bool BlockOverdue { get; init; }

    /// <summary>Có phòng-đơn Booked nhận ngày D và phòng không Hỏng (R-05-02-21).</summary>
    public bool ArrivalToday { get; init; }

    /// <summary>Cần dọn gấp (R-05-02-19).</summary>
    public bool UrgentClean { get; init; }

    /// <summary>Có phòng-đơn Booked giao khoảng hiệu lực của một khoá (R-05-01-33).</summary>
    public bool NeedsReassign { get; init; }

    /// <summary>Phòng Hỏng còn phòng-đơn Checkin ⇒ ngày giờ trả muộn nhất (R-05-01-34).</summary>
    public DateTime? StillOccupiedUntil { get; init; }

    /// <summary>Phòng-đơn quyết định trạng thái (0–2: Sắp trả có thêm Booked đến cùng ngày — R-05-02-25 (c)).</summary>
    public IReadOnlyList<ReservationRoom> Deciding { get; init; } = [];
}
