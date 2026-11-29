namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Một khách trả qua VW-09: <see cref="Id"/>, <see cref="HotelId"/> và ĐÚNG những cột người gọi đã nêu (R-03-03-52). Cột không nêu KHÔNG có trong <see cref="Columns"/>.
/// </summary>
public class CustomerDirectoryRowDTO
{
    /// <summary>Id khách.</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn.</summary>
    public int HotelId { get; set; }

    /// <summary>Tên cột → giá trị (cột <c>Consents</c> là danh sách <see cref="CustomerDirectoryConsentDTO"/>).</summary>
    public Dictionary<string, object?> Columns { get; set; } = new(StringComparer.Ordinal);
}
