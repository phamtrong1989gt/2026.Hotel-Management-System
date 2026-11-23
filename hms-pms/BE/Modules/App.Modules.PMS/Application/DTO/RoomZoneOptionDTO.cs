namespace App.Modules.PMS.Application.DTO;

/// <summary>Một khu vực rút gọn cho ô lọc / ô chọn Khu vực của màn Phòng (chỉ khu vực loại <c>Hotel</c> — R-02-05-5; <c>DisplayName</c> = «Mã - Tên»).</summary>
public class RoomZoneOptionDTO
{
    /// <summary>Id khu vực.</summary>
    public int Id { get; set; }

    /// <summary>Mã khu vực.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên khu vực.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Chữ hiển thị «Mã - Tên».</summary>
    public string DisplayName { get; set; } = string.Empty;
}
