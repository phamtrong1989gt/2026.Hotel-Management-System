namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mục ô chọn danh mục theo khách sạn (hình thức thanh toán, nguồn đặt phòng; #114b: loại phòng có trong đơn — <see cref="ReservationRoomCountsDTO.RoomTypes"/>).</summary>
public class ReservationOptionDTO
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
