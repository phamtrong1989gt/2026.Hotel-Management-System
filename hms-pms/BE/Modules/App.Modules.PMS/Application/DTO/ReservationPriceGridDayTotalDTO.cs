namespace App.Modules.PMS.Application.DTO;

/// <summary>Tổng giá của MỘT đêm trên trang lưới giá (hàng «Tổng theo đêm»).</summary>
public class ReservationPriceGridDayTotalDTO
{
    /// <summary>Ngày của đêm.</summary>
    public DateTime Date { get; set; }

    /// <summary>Tổng giá các ô hiệu lực của đêm trong trang.</summary>
    public decimal Total { get; set; }
}
