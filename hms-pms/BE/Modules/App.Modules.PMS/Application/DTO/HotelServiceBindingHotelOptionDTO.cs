namespace App.Modules.PMS.Application.DTO;

/// <summary>Một khách sạn ĐƯỢC PHÉP của người dùng (SearchHotels, A-88): hiện CHỈ khách sạn của vai trò (H1 / A-83; Q-75 mở).</summary>
public class HotelServiceBindingHotelOptionDTO
{
    /// <summary>Id khách sạn.</summary>
    public int Id { get; set; }

    /// <summary>Mã khách sạn.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên khách sạn.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Nhãn hiển thị «Mã - Tên».</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>true = khách sạn của vai trò đang dùng (chọn sẵn ở ô lọc).</summary>
    public bool IsCurrent { get; set; }
}
