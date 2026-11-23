namespace App.Modules.PMS.Application.DTO;

/// <summary>Một khách sạn của ô lọc Khách sạn (VW-07; <c>SearchHotels</c>): chỉ khách sạn đang Sử dụng + khách sạn của vai trò (<see cref="IsCurrent"/>).</summary>
public class PartnerGroupHotelOptionDTO
{
    /// <summary>Id khách sạn (giá trị ô lọc <c>hotelId</c>).</summary>
    public int Id { get; set; }

    /// <summary>Mã khách sạn.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên khách sạn.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Nhãn hiện ở ô chọn: «Mã - Tên».</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>true = khách sạn của vai trò đang dùng (chọn khách sạn này ⇒ màn mở khoá nút ghi; khác ⇒ CHỈ ĐỌC — R-03-01-2).</summary>
    public bool IsCurrent { get; set; }
}
