namespace App.Modules.PMS.Application.DTO;

/// <summary>Ngữ cảnh form tạo đơn (R-06-02-3/4/6/8): ngày hệ thống, giờ chuẩn nhận / trả (CF-07), CF-10, CF-16, hình thức thanh toán và nguồn đặt phòng ĐANG Sử dụng, đã gán dịch vụ tiền phòng chưa.</summary>
public class ReservationFormContextDTO
{
    public DateTime? SystemDate { get; set; }

    /// <summary>Ngày đồng hồ trừ ngày hệ thống (dương = trễ) — A-237; cùng phép tính với màn Đóng ngày.</summary>
    public int? LagDays { get; set; }
    public string? CheckInTimeStandard { get; set; }
    public string? CheckOutTimeStandard { get; set; }
    public int MaxRoomsPerReservation { get; set; }

    /// <summary>CF-16 của khách sạn — CHỈ để tương thích: KHÔNG dùng theo dev 2026-12-04 (decisions #95 — máy chủ chặn <c>HET_PHONG</c> khi vượt Tồn THẬT, không còn nới theo CF-16); trần ô Số phòng = Tồn.</summary>
    public int? OverbookingLimit { get; set; }
    public int MinutesBlock { get; set; }
    public bool HasRoomDayBinding { get; set; }
    public bool HasRoomHourBinding { get; set; }
    public List<ReservationOptionDTO> Payments { get; set; } = [];
    public List<ReservationOptionDTO> BookingStatuses { get; set; } = [];

    /// <summary>Đối tác mặc định «Khách lẻ» (đang Sử dụng, nhóm đang Sử dụng) để form điền sẵn nhóm + đối tác; null nếu không có (dev chốt 2026-12-03).</summary>
    public ReservationDefaultPartnerDTO? DefaultPartner { get; set; }

    /// <summary>Ô «Phương thức cọc» (R-06-02-37): dịch vụ Payment + PaymentKind Deposit đang Sử dụng, theo Tên (dev chốt 2026-12-03).</summary>
    public List<ReservationDepositServiceDTO> DepositServices { get; set; } = [];

    /// <summary>Dịch vụ chọn sẵn: gán HSB <c>DEPOSIT</c> (còn hợp lệ) ⇒ nó; danh sách một mục ⇒ mục đó; còn lại null.</summary>
    public int? DefaultDepositServiceId { get; set; }

    /// <summary>Mốc giờ do máy chủ tính (A-233); trống khi khách sạn chưa có ngày hệ thống.</summary>
    public TimeMarksDTO? TimeMarks { get; set; }
}
