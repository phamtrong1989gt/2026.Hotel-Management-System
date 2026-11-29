namespace App.Modules.PMS.Application.DTO;

/// <summary>Giá tham khảo của một (loại phòng, nhóm nguồn khách) (R-06-02-9…11): giá từng đêm thuê ngày HOẶC kết quả kiểm bảng giá giờ. Chỉ tham khảo, không ghi.</summary>
public class ReservationPriceQuoteDTO
{
    public List<ReservationPriceNightDTO> Nights { get; set; } = [];
    public string? MissingMessage { get; set; }
    public string? MissingCode { get; set; }
}
