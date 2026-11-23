namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Một khu vực rút gọn của khách sạn đang mở cho ô LỌC / ô CHỌN Khu vực (GET SearchZones · SearchActiveZones — PRD 5.5 / 5.6): chỉ Id + Mã + Tên + nhãn «Mã - Tên»; KHÔNG lộ cột khác của khu vực (Loại, trạng thái, kiểm toán).
/// </summary>
public class FloorZoneOptionDTO
{
    /// <summary>Id khu vực (giá trị của ô).</summary>
    public int Id { get; set; }

    /// <summary>Mã khu vực.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên khu vực.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Nhãn hiển thị trong ô chọn: «Mã - Tên».</summary>
    public string DisplayName { get; set; } = string.Empty;
}
