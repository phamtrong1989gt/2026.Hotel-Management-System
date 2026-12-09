namespace App.Modules.PMS.Application.DTO;

/// <summary>Xem trước sao chép hồ sơ khách (R-03-08-2/7): khách sạn nguồn / đích, trần CF-11 và từng dòng. KHÔNG ghi gì.</summary>
public class CustomerCopyPreviewDTO
{
    /// <summary>Khách sạn nguồn.</summary>
    public int SourceHotelId { get; set; }

    /// <summary>Tên khách sạn nguồn.</summary>
    public string SourceHotelName { get; set; } = string.Empty;

    /// <summary>Khách sạn đích (của vai trò).</summary>
    public int TargetHotelId { get; set; }

    /// <summary>Tên khách sạn đích.</summary>
    public string TargetHotelName { get; set; } = string.Empty;

    /// <summary>CF-11 của đích (số khách tối đa mỗi lần).</summary>
    public int Limit { get; set; }

    /// <summary>Các dòng.</summary>
    public List<CustomerCopyPreviewRowDTO> Rows { get; set; } = [];
}
