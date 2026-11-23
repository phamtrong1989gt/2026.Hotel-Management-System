using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một nhóm đối tác trả cho lưới / hộp sửa: các cột nghiệp vụ + tên khách sạn (cột «Khách sạn» của lưới — dịch vụ gắn theo lô) + 4 cột kiểm toán kèm người tạo / sửa.</summary>
public class PartnerGroupDTO
{
    /// <summary>Khoá chính.</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn của bản ghi (chỉ để hiển thị / so với khách sạn của vai trò ở giao diện; KHÔNG dùng để ghi).</summary>
    public int HotelId { get; set; }

    /// <summary>Tên khách sạn (dịch vụ gắn; rỗng khi không còn khách sạn).</summary>
    public string HotelName { get; set; } = string.Empty;

    /// <summary>Mã nhóm.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên nhóm.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false).</summary>
    public bool Status { get; set; }

    /// <summary>Nhóm OTA.</summary>
    public bool IsOta { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (Id tài khoản).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Người tạo (gắn qua <c>IUserMappingService</c>).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất (Id tài khoản).</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Người sửa gần nhất (gắn qua <c>IUserMappingService</c>).</summary>
    public MinApplicationUserDTO? UpdatedUserObject { get; set; }
}
