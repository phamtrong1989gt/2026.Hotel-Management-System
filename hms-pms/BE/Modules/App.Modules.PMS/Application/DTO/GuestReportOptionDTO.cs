namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mục của ô lọc (loại phòng, loại dịch vụ, dịch vụ, đối tác) — kể cả bản ghi Ngừng sử dụng kèm cờ. Không có liên hệ.</summary>
public class GuestReportOptionDTO
{
    /// <summary>Mã.</summary>
    public int Id { get; set; }

    /// <summary>Mã hiển thị.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>true = Sử dụng; false = Ngừng sử dụng (FE gắn nhãn).</summary>
    public bool Status { get; set; }

    /// <summary>Cha (dịch vụ ⇒ loại dịch vụ; đối tác ⇒ nhóm nguồn khách) hoặc null.</summary>
    public int? ParentId { get; set; }
}
