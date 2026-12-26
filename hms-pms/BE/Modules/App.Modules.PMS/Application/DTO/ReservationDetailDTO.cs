namespace App.Modules.PMS.Application.DTO;

/// <summary>Hộp thoại đơn (R-06-01-11/12): đơn mới nhất + nhãn tra theo Id (kể cả bản ghi Ngừng sử dụng); KHÔNG nạp phòng-đơn. <see cref="ReadOnly"/> true khi đơn không còn Booked / Checkin (R-06-01-12).</summary>
public class ReservationDetailDTO : ReservationDTO
{
    public int PartnerGroupId { get; set; }
    public int? PaymentId { get; set; }
    public string? PaymentName { get; set; }
    public int? BookingStatusId { get; set; }
    // BookingStatusName: kế thừa từ ReservationDTO (dev 2026-12-03 — cột «Nguồn đặt phòng» của danh sách); GetById vẫn điền.
    public int? OrdererCustomerId { get; set; }
    public bool AutoMoveToMain { get; set; }
    public bool IsBreakfast { get; set; }
    public string? ColorVisitors { get; set; }
    public bool ReadOnly { get; set; }
    public int ExportLimit { get; set; } = 100;

    /// <summary>
    /// (A-146) Người đặt đã ẩn danh hoá: bản sao người đặt của đơn đã bị che (EV-24 — họ tên «ĐÃ ẨN DANH», không điện thoại / email) HOẶC hồ sơ khách <see cref="OrdererCustomerId"/> đã ẩn danh hoá (VW-09).
    /// FE dùng cờ này thay so chuỗi «ĐÃ ẨN DANH» (không điền sẵn người đặt).
    /// </summary>
    public bool OrdererAnonymized { get; set; }

    /// <summary>Mốc giờ do máy chủ tính (A-233); trống khi khách sạn chưa có ngày hệ thống.</summary>
    public TimeMarksDTO? TimeMarks { get; set; }
}
