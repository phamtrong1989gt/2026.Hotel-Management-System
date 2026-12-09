namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng (loại phòng) của F-15-16 — R-15-16-13…17.</summary>
public class GuestReportStayRowDTO
{
    /// <summary>Mã loại phòng (null ở hàng Tổng).</summary>
    public int? Id { get; set; }

    /// <summary>Tên loại phòng.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Số phòng-đơn.</summary>
    public int Stays { get; set; }

    /// <summary>Tổng số đêm.</summary>
    public int Nights { get; set; }

    /// <summary>Số đêm trung bình (2 chữ số; null ⇒ «-»).</summary>
    public decimal? AverageNights { get; set; }

    /// <summary>Tổng số khách (GuestCount).</summary>
    public int Guests { get; set; }

    /// <summary>Số khách trung bình (2 chữ số; null ⇒ «-»).</summary>
    public decimal? AverageGuests { get; set; }
}
