namespace App.Modules.PMS.Application.DTO;

/// <summary>Khách sạn đang xem đã có đối tác mặc định «Khách lẻ» chưa (dải cảnh báo đầu danh sách — R-03-02-27).</summary>
public class PartnerDefaultStatusDTO
{
    /// <summary>Khách sạn được hỏi.</summary>
    public int HotelId { get; set; }

    /// <summary>true = đã có đối tác mặc định (ẩn dải).</summary>
    public bool HasDefault { get; set; }
}
