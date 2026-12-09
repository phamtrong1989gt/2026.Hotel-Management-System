using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một phòng của Sơ đồ phòng (GET GetRooms) — trạng thái tính khi đọc (A-45) + thanh đơn / khoảng khoá của khoảng xem (Lịch).</summary>
public class RoomPlanRoomDTO
{
    /// <summary>Id phòng.</summary>
    public int Id { get; set; }

    /// <summary>Mã phòng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Loại phòng.</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Tên loại phòng.</summary>
    public string? RoomTypeName { get; set; }

    /// <summary>Khu vực.</summary>
    public int ZoneId { get; set; }

    /// <summary>Tầng.</summary>
    public int FloorId { get; set; }

    /// <summary>Trạng thái nền tại D.</summary>
    public ERoomPlanStatus Status { get; set; }

    /// <summary>Trạng thái hiển thị (9 giá trị).</summary>
    public ERoomPlanDisplayStatus DisplayStatus { get; set; }

    /// <summary>Trạng thái buồng phòng (huy hiệu — R-05-01-13).</summary>
    public EHousekeepingStatus HousekeepingStatus { get; set; }

    /// <summary>Có ghi chú buồng phòng (biểu tượng — R-05-02-20).</summary>
    public bool HasHousekeepingNote { get; set; }

    /// <summary>Huy hiệu «Đến hôm nay» (R-05-02-21).</summary>
    public bool ArrivalToday { get; set; }

    /// <summary>Cần dọn gấp (R-05-02-19).</summary>
    public bool UrgentClean { get; set; }

    /// <summary>Có phòng-đơn Booked giao khoá (R-05-02-20).</summary>
    public bool NeedsReassign { get; set; }

    /// <summary>Loại khoá hiệu lực tại D.</summary>
    public ERoomBlockType? BlockType { get; set; }

    /// <summary>Lý do khoá.</summary>
    public string? BlockReason { get; set; }

    /// <summary>Nhãn «Quá hạn dự kiến» (R-05-01-32).</summary>
    public bool BlockOverdue { get; set; }

    /// <summary>«Còn khách, trả [ngày]» khi phòng Hỏng còn phòng-đơn Checkin (R-05-01-34).</summary>
    public DateTime? StillOccupiedUntil { get; set; }

    /// <summary>Lý do ở nhóm ngoài tập cho thuê (null = thuộc tập hiển thị).</summary>
    public ERoomPlanOutOfSetReason? OutOfSetReason { get; set; }

    /// <summary>Đối tác của phòng-đơn quyết định trạng thái (R-05-02-20).</summary>
    public string? DecidingPartnerName { get; set; }

    /// <summary>Người đặt của phòng-đơn quyết định.</summary>
    public string? DecidingOrdererName { get; set; }

    // R88-OK: danh sách TÍNH TOÁN (tên nhãn tra theo Id), không phải bản ghi con.
    /// <summary>Tên nhãn Ghi chú nâng cao (mọi Type — R-05-02-23).</summary>
    public List<string> AdvancedNoteNames { get; set; } = [];

    // R88-OK: danh sách TÍNH TOÁN cho khoảng xem, không phải bản ghi con.
    /// <summary>Thanh đơn trong khoảng xem (chỉ khi có FromDate + Days).</summary>
    public List<RoomPlanBarDTO> Bars { get; set; } = [];

    // R88-OK: danh sách TÍNH TOÁN cho khoảng xem, không phải bản ghi con.
    /// <summary>Khoảng khoá giao khoảng xem (tô nền Hỏng — R-05-01-6, 32).</summary>
    public List<RoomPlanBlockSpanDTO> BlockSpans { get; set; } = [];
}
