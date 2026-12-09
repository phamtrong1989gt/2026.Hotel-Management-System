namespace App.Modules.PMS.Application.DTO;

/// <summary>Một loại khiếu nại cho ô chọn / ô lọc (VW-10; R-13-01-7, R-13-04-5).</summary>
public class ComplaintCategoryOptionDTO
{
    /// <summary>Mã loại.</summary>
    public int Id { get; set; }

    /// <summary>Mã.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Đang Sử dụng (hộp ghi chỉ lấy loại true).</summary>
    public bool Status { get; set; }
}
