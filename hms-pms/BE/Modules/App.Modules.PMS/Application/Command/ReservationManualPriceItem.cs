namespace App.Modules.PMS.Application.Command;

/// <summary>Giá nhập tay của MỘT đêm (lưới ngày và giá, R-06-02-12).</summary>
public class ReservationManualPriceItem
{
    /// <summary>Ngày của đêm.</summary>
    public DateTime Date { get; set; }

    /// <summary>Giá (đồng, đã gồm thuế phí) từ 0 đến 9999999999999.</summary>
    public decimal? Price { get; set; }
}
