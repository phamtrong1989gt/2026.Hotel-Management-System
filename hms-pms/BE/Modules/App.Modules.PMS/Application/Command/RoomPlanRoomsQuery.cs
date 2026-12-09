using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh nạp phòng của MỘT nhóm tầng đang mở (hoặc nhóm «ngoài tập cho thuê còn đơn mở») — GET GetRooms (F-05-01 R-05-01-19, 26, 37, 38; F-05-02 R-05-02-14, 18, 29, 32). 50 phòng một trang (DC-14).
/// Hộp chọn áp ở máy chủ: nhóm nền lấy hợp · nhóm buồng phòng lấy hợp (rỗng = không hạn chế) · Cần dọn gấp ⇒ giao (R-05-02-18). <see cref="FromDate"/> + <see cref="Days"/> chỉ có ở Lịch phòng (thêm thanh đơn).
/// </summary>
public class RoomPlanRoomsQuery : RoomPlanFilterQuery
{
    /// <summary>Tầng của nhóm đang mở (bắt buộc khi <see cref="OutOfSet"/> = false).</summary>
    public int? FloorId { get; set; }

    /// <summary>Nạp nhóm «Phòng ngoài tập cho thuê còn đơn mở» thay cho một tầng (R-05-01-37) — hộp chọn và bộ lọc Khu vực / Tầng không áp.</summary>
    public bool OutOfSet { get; set; }

    /// <summary>Ô nền đang bật (RỖNG / vắng = cả năm ô — R-05-01-26; binder dấu phẩy trả [] khi vắng khoá ⇒ luật chốt «rỗng = cả năm», FE không gọi khi tắt cả năm).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedEnumListBinder<ERoomPlanStatus>))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<ERoomPlanStatus> BaseStatuses { get; set; } = [];

    /// <summary>Ô buồng phòng đang bật (rỗng = không hạn chế — R-05-02-18; ô Bẩn của Lịch = [Dirty] — R-05-01-26).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedEnumListBinder<EHousekeepingStatus>))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<EHousekeepingStatus> HousekeepingStatuses { get; set; } = [];

    /// <summary>Hộp «Cần dọn gấp» bật ⇒ chỉ giữ phòng cần dọn gấp (R-05-02-19).</summary>
    public bool UrgentOnly { get; set; }

    /// <summary>Ngày đầu của khoảng xem (Lịch phòng); trống ⇒ không nạp thanh đơn.</summary>
    public DateTime? FromDate { get; set; }

    /// <summary>Khoảng xem 7 / 15 / 31 ngày (Lịch phòng — R-05-01-18).</summary>
    public int? Days { get; set; }

    /// <summary>Trang (từ 1).</summary>
    public int PageIndex { get; set; } = 1;

    /// <summary>Cỡ trang (≤ 50 — DC-14).</summary>
    public int PageSize { get; set; } = 50;
}
