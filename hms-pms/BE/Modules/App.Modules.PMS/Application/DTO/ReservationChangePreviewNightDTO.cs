namespace App.Modules.PMS.Application.DTO;

/// <summary>Một đêm trong xem trước thao tác nhạy cảm: phòng-đơn, phòng, ngày, giá cũ / mới; <see cref="Reason"/> khi đêm GIỮ NGUYÊN (<c>Posted</c> đã ghi tiền phòng · <c>Manual</c> giá tay · <c>Past</c> trước ngày hệ thống).</summary>
public class ReservationChangePreviewNightDTO
{
    public int ReservationRoomId { get; set; }
    public string? RoomCode { get; set; }
    public string? RoomTypeName { get; set; }
    public DateTime Date { get; set; }
    public decimal OldPrice { get; set; }
    public decimal? NewPrice { get; set; }
    public string? Reason { get; set; }
}
