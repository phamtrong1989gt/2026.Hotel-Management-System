namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mục của ô chọn (loại phòng, kho, đối tác) — kể cả Ngừng sử dụng (nhãn).</summary>
public class OperationsReportOptionDTO
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>Mã.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Đang sử dụng (false ⇒ nhãn «Ngừng sử dụng»).</summary>
    public bool Status { get; set; }
}
