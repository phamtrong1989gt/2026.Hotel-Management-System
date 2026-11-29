namespace App.Modules.PMS.Application.DTO;

/// <summary>Một khách sạn của ô lọc Khách sạn của màn Đối tác (VW-07; <c>SearchHotels</c>): khách sạn đang Sử dụng + khách sạn của vai trò (<see cref="IsCurrent"/>).</summary>
public class PartnerHotelOptionDTO
{
    /// <summary>Id khách sạn (giá trị ô lọc <c>hotelId</c>).</summary>
    public int Id { get; set; }

    /// <summary>Mã khách sạn.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên khách sạn.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Nhãn hiện ở ô chọn: «Mã - Tên».</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>true = khách sạn của vai trò (chọn khách sạn khác ⇒ màn CHỈ ĐỌC — R-03-02-2).</summary>
    public bool IsCurrent { get; set; }
}
