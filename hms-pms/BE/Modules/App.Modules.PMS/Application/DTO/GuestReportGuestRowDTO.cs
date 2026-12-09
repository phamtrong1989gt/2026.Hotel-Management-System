namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng của F-15-14 (quốc tịch hoặc hạng khách, hoặc dòng «Chưa phân hạng» / «Đã ẩn danh hoá») — R-15-14-17…20.</summary>
public class GuestReportGuestRowDTO
{
    /// <summary>Mã quốc tịch / hạng (null ở dòng đặc biệt và hàng Tổng).</summary>
    public int? Id { get; set; }

    /// <summary>Tên quốc tịch / hạng / nhãn dòng.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Cột Trong nước (Theo quốc tịch): true / false; null ở «Đã ẩn danh hoá».</summary>
    public bool? IsDomestic { get; set; }

    /// <summary>Cột Nổi bật (Theo hạng khách); null ở dòng đặc biệt.</summary>
    public bool? IsHighlighted { get; set; }

    /// <summary>Số khách (hồ sơ khác nhau).</summary>
    public int Guests { get; set; }

    /// <summary>Tỷ trọng % (null ⇒ «-»).</summary>
    public decimal? SharePercent { get; set; }
}
