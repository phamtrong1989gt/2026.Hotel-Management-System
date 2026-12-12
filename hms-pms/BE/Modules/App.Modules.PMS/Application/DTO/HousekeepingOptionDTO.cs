namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mục của ô lọc Khu vực / Tầng / Loại phòng ở lưới buồng phòng — chỉ đủ để chọn (Id + chữ hiện).</summary>
public class HousekeepingOptionDTO
{
    /// <summary>Id của khu vực / tầng / loại phòng.</summary>
    public int Id { get; set; }

    /// <summary>Chữ hiện «Mã - Tên»; tầng kèm tên khu vực.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Khu vực của tầng (chỉ <c>SearchFloors</c> điền) — ô lọc Tầng thu hẹp theo Khu vực đang lọc.</summary>
    public int? ZoneId { get; set; }
}
