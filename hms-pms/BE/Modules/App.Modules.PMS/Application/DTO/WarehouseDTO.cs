using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// DTO đầy đủ của kho (SearchPaged · GetById · Create · Edit · Delete) — phẳng, ánh xạ 1-1 từ <c>Warehouse</c>, KHÔNG có <c>HotelId</c> (khách sạn do máy chủ suy từ vai trò — R-02-16-1, A-83; giao diện không cần).
/// Người tạo / người sửa gắn qua <c>IUserMappingService</c> (<see cref="MinApplicationUserDTO"/> — chỉ Id + tên hiển thị + ảnh, không lộ email / điện thoại). Giao diện nhận biết Kho chính bằng <see cref="Code"/> = <c>KHO_CHINH</c> (GAP G3 — không có cột đánh dấu).
/// </summary>
public class WarehouseDTO
{
    /// <summary>Khoá chính.</summary>
    public int Id { get; set; }

    /// <summary>Mã kho (<c>KHO_CHINH</c> = Kho chính).</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên kho.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false) — tên cột <c>IsActive</c>, KHÔNG phải <c>Status</c> (R-02-16-10).</summary>
    public bool IsActive { get; set; }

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
