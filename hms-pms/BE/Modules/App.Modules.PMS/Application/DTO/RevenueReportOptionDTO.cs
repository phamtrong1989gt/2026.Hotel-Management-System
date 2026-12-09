namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mục của ô lọc (loại phòng, loại dịch vụ, nhóm nguồn khách, đối tác) — kể cả bản ghi Ngừng sử dụng kèm cờ (R-15-01-12, R-15-13-13). Không có liên hệ.</summary>
public class RevenueReportOptionDTO
{
    /// <summary>Mã.</summary>
    public int Id { get; set; }

    /// <summary>Mã hiển thị.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>true = Sử dụng; false = Ngừng sử dụng (FE gắn nhãn).</summary>
    public bool Status { get; set; }

    /// <summary>Nhóm cha (đối tác ⇒ nhóm nguồn khách mặc định) hoặc null.</summary>
    public int? ParentId { get; set; }
}
