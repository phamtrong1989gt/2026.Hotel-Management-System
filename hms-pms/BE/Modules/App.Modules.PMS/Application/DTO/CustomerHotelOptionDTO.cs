namespace App.Modules.PMS.Application.DTO;

/// <summary>Một khách sạn của ô lọc Khách sạn (R-03-03-4).</summary>
public class CustomerHotelOptionDTO
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>Mã.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>«Mã - Tên».</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Là khách sạn của vai trò đang dùng.</summary>
    public bool IsCurrent { get; set; }

    /// <summary>Đợt 2 (A-129 mục 3): <c>true</c> = được làm khách sạn NGUỒN của «Sao chép về khách sạn của tôi» (người dùng có vai trò ở khách sạn này, đang Sử dụng, khác khách sạn của vai trò — R-03-08-4).</summary>
    public bool CanCopyFrom { get; set; }
}
