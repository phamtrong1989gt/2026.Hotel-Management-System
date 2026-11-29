namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Một đối tác công bố cho module khác qua VW-09 (<see cref="IPartnerDirectory"/>; R-03-02-25/26): CHỈ cột nhóm (a) của đối tác — không cột kiểm toán, không người tạo / sửa.
/// </summary>
public class PartnerDirectoryItemDTO
{
    /// <summary>Id đối tác.</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn.</summary>
    public int HotelId { get; set; }

    /// <summary>Nhóm nguồn khách.</summary>
    public int PartnerGroupId { get; set; }

    /// <summary>Tên nhóm nguồn khách.</summary>
    public string PartnerGroupName { get; set; } = string.Empty;

    /// <summary>Mã đối tác.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên đối tác.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Mã số thuế (người mua hoá đơn — MOD-09 chép snapshot).</summary>
    public string? TaxCode { get; set; }

    /// <summary>Điện thoại.</summary>
    public string? Phone { get; set; }

    /// <summary>Email.</summary>
    public string? Email { get; set; }

    /// <summary>Địa chỉ.</summary>
    public string? Address { get; set; }

    /// <summary>Đối tác mặc định «Khách lẻ» (MOD-08 nhận biết — R-03-02-23).</summary>
    public bool IsDefault { get; set; }

    /// <summary>Sử dụng (true) / Không sử dụng (false).</summary>
    public bool Status { get; set; }
}
