namespace App.Modules.PMS.Application.DTO;

/// <summary>Ngữ cảnh form tạo đơn (R-06-02-3/4/6/8): ngày hệ thống, giờ chuẩn nhận / trả (CF-07), CF-10, CF-16, hình thức thanh toán và nguồn đặt phòng ĐANG Sử dụng, đã gán dịch vụ tiền phòng chưa.</summary>
public class ReservationFormContextDTO
{
    public DateTime? SystemDate { get; set; }
    public string? CheckInTimeStandard { get; set; }
    public string? CheckOutTimeStandard { get; set; }
    public int MaxRoomsPerReservation { get; set; }
    public int? OverbookingLimit { get; set; }
    public int MinutesBlock { get; set; }
    public bool HasRoomDayBinding { get; set; }
    public bool HasRoomHourBinding { get; set; }
    public List<ReservationOptionDTO> Payments { get; set; } = [];
    public List<ReservationOptionDTO> BookingStatuses { get; set; } = [];
}
