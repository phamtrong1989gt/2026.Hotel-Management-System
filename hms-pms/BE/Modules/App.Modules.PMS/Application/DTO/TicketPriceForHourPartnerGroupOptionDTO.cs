namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mục của ô chọn / ô lọc nhóm nguồn khách (R-04-02-3/29).</summary>
public class TicketPriceForHourPartnerGroupOptionDTO
{
    /// <summary>Id nhóm.</summary>
    public int Id { get; set; }

    /// <summary>Tên nhóm.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Nhóm đang có ít nhất một tiêu đề giá giờ đang bật.</summary>
    public bool HasActivePrice { get; set; }

    /// <summary>Nhãn hiện trong ô chọn (thêm « (chưa có giá giờ)» khi nhóm đang Sử dụng chưa có tiêu đề bật).</summary>
    public string DisplayName { get; set; } = string.Empty;
}
