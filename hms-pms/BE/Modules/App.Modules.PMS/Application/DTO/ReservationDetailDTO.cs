namespace App.Modules.PMS.Application.DTO;

/// <summary>Hộp thoại đơn (R-06-01-11/12): đơn mới nhất + nhãn tra theo Id (kể cả bản ghi Ngừng sử dụng); KHÔNG nạp phòng-đơn. <see cref="ReadOnly"/> true khi đơn không còn Booked / Checkin (R-06-01-12).</summary>
public class ReservationDetailDTO : ReservationDTO
{
    public int PartnerGroupId { get; set; }
    public int? PaymentId { get; set; }
    public string? PaymentName { get; set; }
    public int? BookingStatusId { get; set; }
    public string? BookingStatusName { get; set; }
    public int? OrdererCustomerId { get; set; }
    public bool AutoMoveToMain { get; set; }
    public bool IsBreakfast { get; set; }
    public string? ColorVisitors { get; set; }
    public bool ReadOnly { get; set; }
    public int ExportLimit { get; set; } = 100;
}
