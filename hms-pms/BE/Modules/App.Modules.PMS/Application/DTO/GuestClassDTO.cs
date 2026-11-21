using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// DTO đầy đủ của hạng khách (SearchPaged · GetById · Create · Edit · Delete) — phẳng, ánh xạ 1-1 từ <c>GuestClass</c>.
/// Người tạo / người sửa gắn qua <c>IUserMappingService</c> (<see cref="MinApplicationUserDTO"/> — chỉ Id + tên hiển thị + ảnh, không lộ email / điện thoại).
/// </summary>
public class GuestClassDTO
{
    /// <summary>Khoá chính.</summary>
    public int Id { get; set; }

    /// <summary>Mã hạng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên hạng.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Ghi chú (tuỳ chọn).</summary>
    public string? Note { get; set; }

    /// <summary>Cờ nổi bật (VW-10).</summary>
    public bool IsHighlighted { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false).</summary>
    public bool Status { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (Id; 0 = Hệ thống — dữ liệu nạp).</summary>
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
