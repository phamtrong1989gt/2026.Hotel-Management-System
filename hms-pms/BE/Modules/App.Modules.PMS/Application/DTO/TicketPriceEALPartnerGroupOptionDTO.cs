namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mục của ô chọn / ô lọc «Nhóm nguồn khách» trong module phụ phí — chỉ dùng Id, Tên, trạng thái của nhóm (R-04-03-3), nhãn «(chưa có phụ phí)» theo R-04-03-30.</summary>
public class TicketPriceEALPartnerGroupOptionDTO
{
    /// <summary>Id nhóm.</summary>
    public int Id { get; set; }

    /// <summary>Tên nhóm.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Nhóm đang có ít nhất một tiêu đề phụ phí đang bật (bất kỳ loại phòng).</summary>
    public bool HasActivePrice { get; set; }

    /// <summary>Nhãn hiện trong ô chọn: Tên, thêm « (chưa có phụ phí)» cho nhóm đang Sử dụng chưa có tiêu đề bật.</summary>
    public string DisplayName { get; set; } = string.Empty;
}
