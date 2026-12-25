namespace App.Modules.PMS.Application.DTO;

/// <summary>Một gợi ý của ô «Phòng / đơn» ở hộp ghi / sửa khiếu nại (GET ReservationOptions — F-13-01 R-13-01-5 / 6).</summary>
public class ComplaintReservationChoiceDTO
{
    /// <summary>Mã đơn (giá trị của ô).</summary>
    public int Id { get; set; }

    /// <summary>Nhãn dựng ở máy chủ: phòng · mã đặt phòng · khách · trạng thái đơn.</summary>
    public string Name { get; set; } = string.Empty;
}
