using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// DTO đầy đủ của ghi chú nâng cao (SearchPaged · GetById · Create · Edit · Delete) — phẳng, ánh xạ 1-1 từ <c>AdvancedNote</c>, KHÔNG mang <c>HotelId</c> (khách sạn do máy chủ suy từ vai trò, client không gửi / không cần — A-83, R-01-05-17).
/// Người tạo / người sửa gắn qua <c>IUserMappingService</c> (<see cref="MinApplicationUserDTO"/> — chỉ Id + tên hiển thị + ảnh, không lộ email / điện thoại).
/// </summary>
public class AdvancedNoteDTO
{
    /// <summary>Khoá chính.</summary>
    public int Id { get; set; }

    /// <summary>Mã ghi chú nâng cao.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên ghi chú nâng cao.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Loại (Khách thấy được · Chỉ nhân viên thấy); <c>null</c> = «Chưa phân loại» (giao diện hiện chữ).</summary>
    public EAdvancedNoteType? Type { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false).</summary>
    public bool Status { get; set; }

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
