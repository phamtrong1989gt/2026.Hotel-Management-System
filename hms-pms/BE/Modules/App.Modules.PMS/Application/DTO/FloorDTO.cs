using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// DTO đầy đủ của tầng (SearchPaged · GetById · Create · Edit · Delete) — phẳng, ánh xạ 1-1 từ <c>Floor</c>, KHÔNG có <c>HotelId</c> (khách sạn do máy chủ suy từ vai trò — R-02-03-1, A-83; giao diện không cần).
/// <see cref="ZoneName"/> là thuộc tính chuỗi PHẲNG do dịch vụ gắn theo lô (MỘT truy vấn khu vực mỗi trang — model.yaml <c>lookupHydration</c> id-only, decisions #13); KHÔNG <c>ZoneObject</c> / <c>MinZoneDTO</c>.
/// Người tạo / người sửa gắn qua <c>IUserMappingService</c> (<see cref="MinApplicationUserDTO"/> — chỉ Id + tên hiển thị + ảnh, không lộ email / điện thoại).
/// </summary>
public class FloorDTO
{
    /// <summary>Khoá chính.</summary>
    public int Id { get; set; }

    /// <summary>Khu vực của tầng (Id) — bất biến sau khi tạo (R-02-03-2).</summary>
    public int ZoneId { get; set; }

    /// <summary>Tên khu vực (gắn sau khi ánh xạ); rỗng khi không tìm thấy khu vực (dữ liệu lệch — PRD 9.12 [AI-PROPOSED]).</summary>
    public string ZoneName { get; set; } = string.Empty;

    /// <summary>Mã tầng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên tầng.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Thứ tự hiển thị (0..9999).</summary>
    public int Order { get; set; }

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
