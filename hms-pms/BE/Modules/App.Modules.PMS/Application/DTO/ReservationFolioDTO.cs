namespace App.Modules.PMS.Application.DTO;

/// <summary>Một Folio của đơn ở tab «Giao dịch»: sổ quỹ chung (khoá 0) hoặc phòng-đơn.</summary>
public class ReservationFolioDTO
{
    /// <summary>0 = sổ quỹ chung, số khác = Id phòng-đơn.</summary>
    public int Key { get; set; }

    /// <summary>Mã phòng đã xếp (trống = sổ quỹ chung hoặc chưa gán phòng).</summary>
    public string? RoomCode { get; set; }

    /// <summary>Trạng thái phòng-đơn (trống với sổ quỹ chung).</summary>
    public byte? Status { get; set; }
}
