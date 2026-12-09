namespace App.Modules.PMS.Application.DTO;

/// <summary>Một người dùng của lõi cho ô chọn người phụ trách / ô lọc (R-13-03-6, R-13-04-6).</summary>
public class ComplaintUserOptionDTO
{
    /// <summary>Mã người dùng của lõi.</summary>
    public int Id { get; set; }

    /// <summary>Tên hiển thị.</summary>
    public string DisplayName { get; set; } = string.Empty;
}
