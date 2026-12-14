using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// DTO đầy đủ của loại phòng (SearchPaged · GetById · Create · Edit · Delete · Export) — phẳng, ánh xạ 1-1 từ <c>RoomType</c>, KHÔNG có <c>HotelId</c> (khách sạn do máy chủ suy từ vai trò — R-02-04-1, A-83; giao diện không cần).
/// Người tạo / người sửa gắn qua <c>IUserMappingService</c> (<see cref="MinApplicationUserDTO"/> — chỉ Id + tên hiển thị + ảnh, không lộ email / điện thoại).
/// </summary>
public class RoomTypeDTO
{
    /// <summary>Khoá chính.</summary>
    public int Id { get; set; }

    /// <summary>Mã loại phòng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên loại phòng.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Sức chứa mặc định (1..20).</summary>
    public int GuestNumber { get; set; }

    /// <summary>Thứ tự hiển thị (0..9999).</summary>
    public int Order { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false).</summary>
    public bool Status { get; set; }

    /// <summary>«Không lưu trú» — phòng cho thuê không ở qua đêm (R-02-04-22).</summary>
    public bool IsNonLodging { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (Id).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Người tạo (gắn sau khi ánh xạ).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất (Id).</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Người sửa gần nhất (gắn sau khi ánh xạ).</summary>
    public MinApplicationUserDTO? UpdatedUserObject { get; set; }
}
