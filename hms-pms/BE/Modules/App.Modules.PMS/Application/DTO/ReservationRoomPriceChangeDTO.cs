namespace App.Modules.PMS.Application.DTO;

/// <summary>Một đêm đổi giá (bảng «Phòng-đơn · Đêm · Giá cũ · Giá mới · Nguồn» của hộp Lưu giá theo đêm).</summary>
public class ReservationRoomPriceChangeDTO
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Mã phòng đã xếp (trống = chưa xếp).</summary>
    public string? RoomCode { get; set; }

    /// <summary>Ngày của đêm.</summary>
    public DateTime Date { get; set; }

    /// <summary>Giá cũ.</summary>
    public decimal OldPrice { get; set; }

    /// <summary>Giá mới.</summary>
    public decimal NewPrice { get; set; }

    /// <summary>Đêm cũ là giá tay.</summary>
    public bool OldIsManual { get; set; }

    /// <summary>Nguồn giá mới: <c>MANUAL</c> (nhập tay, IsNET true) · <c>RATE</c> (tra lại bảng giá VW-08).</summary>
    public string Source { get; set; } = "MANUAL";

    /// <summary>Giá mới đã gồm thuế phí (MANUAL luôn true; RATE theo dòng bảng giá).</summary>
    public bool? IsNET { get; set; }
}
