namespace App.Modules.PMS.Application.Command;

/// <summary>Phí huỷ nhập cho MỘT dòng của lô Huỷ / NoShow (R-06-11-15): số nguyên đồng 0..9.999.999.999.999; 0 = không ghi phí.</summary>
public class ReservationBatchFeeLine
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Số tiền phí huỷ.</summary>
    public decimal Amount { get; set; }
}
