using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một đối tác trả cho lưới / hộp sửa / tệp xuất: cột nghiệp vụ + tên khách sạn, tên nhóm nguồn khách (dịch vụ gắn theo lô) + cờ email cũ sai dạng + 4 cột kiểm toán kèm người tạo / sửa.</summary>
public class PartnerDTO
{
    /// <summary>Khoá chính.</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn của bản ghi (chỉ để hiển thị / so với khách sạn của vai trò; KHÔNG dùng để ghi).</summary>
    public int HotelId { get; set; }

    /// <summary>Tên khách sạn (dịch vụ gắn).</summary>
    public string HotelName { get; set; } = string.Empty;

    /// <summary>Nhóm nguồn khách.</summary>
    public int PartnerGroupId { get; set; }

    /// <summary>Tên nhóm nguồn khách (dịch vụ gắn; rỗng khi không còn).</summary>
    public string PartnerGroupName { get; set; } = string.Empty;

    /// <summary>Mã đối tác.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên đối tác.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Mã số thuế.</summary>
    public string? TaxCode { get; set; }

    /// <summary>Điện thoại.</summary>
    public string? Phone { get; set; }

    /// <summary>Email.</summary>
    public string? Email { get; set; }

    /// <summary>true = email ĐANG LƯU sai dạng ⇒ giao diện hiện «Email cũ sai dạng, hãy sửa hoặc xoá» (R-03-02-12).</summary>
    public bool EmailInvalid { get; set; }

    /// <summary>Địa chỉ.</summary>
    public string? Address { get; set; }

    /// <summary>true = đối tác mặc định «Khách lẻ» (nhãn «Mặc định»; khoá Trạng thái, ẩn Xoá — R-03-02-24).</summary>
    public bool IsDefault { get; set; }

    /// <summary>Sử dụng (true) / Không sử dụng (false).</summary>
    public bool Status { get; set; }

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
