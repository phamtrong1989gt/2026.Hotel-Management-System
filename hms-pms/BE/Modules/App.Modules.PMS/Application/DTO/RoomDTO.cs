using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Dòng phòng cho lưới và hộp Sửa (F-02-05). Tên khu vực / tầng / loại phòng do dịch vụ gắn THEO LÔ (không N+1); <see cref="ReferenceCount"/> chỉ điền ở <c>GetById</c> (khoá ô Mã khi &gt; 0 — R-02-05-13).
/// Ba cột buồng phòng chỉ HIỆN (MOD-05 sở hữu — R-02-05-7).
/// </summary>
public class RoomDTO
{
    /// <summary>Id phòng.</summary>
    public int Id { get; set; }

    /// <summary>Khu vực (Id).</summary>
    public int ZoneId { get; set; }

    /// <summary>Tên khu vực.</summary>
    public string ZoneName { get; set; } = string.Empty;

    /// <summary>Tầng (Id).</summary>
    public int FloorId { get; set; }

    /// <summary>Tên tầng.</summary>
    public string FloorName { get; set; } = string.Empty;

    /// <summary>Loại phòng (Id).</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Tên loại phòng.</summary>
    public string RoomTypeName { get; set; } = string.Empty;

    /// <summary>Số phòng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Trạng thái buồng phòng (CHỈ HIỆN — MOD-05 ghi).</summary>
    public EHousekeepingStatus HousekeepingStatus { get; set; }

    /// <summary>Ghi chú buồng phòng (CHỈ HIỆN — MOD-05 ghi).</summary>
    public string? HousekeepingNote { get; set; }

    /// <summary>Thời điểm cập nhật buồng phòng gần nhất (CHỈ HIỆN — MOD-05 ghi).</summary>
    public DateTime? HousekeepingUpdatedAt { get; set; }

    /// <summary>Thứ tự hiển thị 0..9999.</summary>
    public int Order { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false).</summary>
    public bool Status { get; set; }

    /// <summary>Tổng số dòng tham chiếu phòng (DC-12) — CHỈ điền ở <c>GetById</c>; &gt; 0 ⇒ khoá ô Mã «Không thể đổi vì đã có N bản ghi khác sử dụng».</summary>
    public int ReferenceCount { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (Id).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Người tạo (hiển thị).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất (Id).</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Người sửa gần nhất (hiển thị).</summary>
    public MinApplicationUserDTO? UpdatedUserObject { get; set; }
}
