namespace App.Modules.PMS.Application.DTO;

/// <summary>Một tầng rút gọn cho ô chọn Tầng (phụ thuộc Khu vực — R-02-05-5; <c>DisplayName</c> = «Mã - Tên»).</summary>
public class RoomFloorOptionDTO
{
    /// <summary>Id tầng.</summary>
    public int Id { get; set; }

    /// <summary>Khu vực của tầng.</summary>
    public int ZoneId { get; set; }

    /// <summary>Mã tầng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên tầng.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Chữ hiển thị «Mã - Tên».</summary>
    public string DisplayName { get; set; } = string.Empty;
}
