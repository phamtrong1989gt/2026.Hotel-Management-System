namespace App.Modules.PMS.Application.Command;

/// <summary>Một đêm của lệnh sửa giá theo đêm (<see cref="EditRoomPricesItem"/>).</summary>
public class EditRoomPricesNight
{
    /// <summary>Ngày của đêm (<c>yyyy-MM-dd</c>; phần giờ bị bỏ).</summary>
    public DateTime Date { get; set; }

    /// <summary>Giá mới (VND, nguyên đồng 0..9.999.999.999.999 — DC-11, đã gồm thuế phí); <c>null</c> ⇒ «tra lại bảng giá» (VW-08).</summary>
    public decimal? Price { get; set; }
}
