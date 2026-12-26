namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả kiểm trước Check-in (R-06-05-4…15): <see cref="BlockCode"/> / <see cref="BlockMessage"/> là lỗi CHẶN đầu tiên (nếu có); chưa chặn thì có cảnh báo mềm, khách trong phòng (kèm ô tick đồng ý) và banner hạng cao. Không ghi gì.</summary>
public class ReservationCheckInPrecheckDTO
{
    public int ReservationRoomId { get; set; }
    public bool CanCheckIn { get; set; }
    public string? BlockCode { get; set; }
    public string? BlockMessage { get; set; }
    public bool OpenGuestPanel { get; set; }
    public DateTime? SystemDate { get; set; }
    public int? ExpectedRoomId { get; set; }
    public List<string> Warnings { get; set; } = [];
    public List<ReservationGuestDTO> Guests { get; set; } = [];
    public List<int> ConsentCandidateIds { get; set; } = [];
    public List<ReservationVipGuestDTO> VipGuests { get; set; } = [];

    /// <summary>Giờ nhận thực tế MẶC ĐỊNH = NGÀY HỆ THỐNG + giờ hiện tại của máy chủ UTC+7 lúc mở hộp (dev chốt 2026-12-04, decisions #101; ĐỔI 2026-12-04 #102 mục 4 — trước: ngày đồng hồ) — người dùng sửa GIỜ rồi xác nhận. A-233: = <c>TimeMarks.CheckInDefault</c> (thuê ngày, đồng hồ đã qua ngày hệ thống ⇒ 23:59).</summary>
    public DateTime DefaultActualCheckInTime { get; set; }

    /// <summary>Giờ chuẩn nhận phòng <c>HH:mm</c> (so sớm / muộn ở hộp — R-06-05-13 (b)): của phòng-đơn, trống thì của khách sạn — cùng thứ tự với phép tính phụ phí của Folio. Chỉ đọc.</summary>
    public string? CheckInTimeStandard { get; set; }

    /// <summary>Phút ân hạn của khách sạn (<c>Hotel.MinutesBlock</c>): trong khoảng này hộp không báo phụ phí đến sớm (R-06-05-31). Chỉ đọc.</summary>
    public int MinutesBlock { get; set; }

    /// <summary>Mốc giờ do máy chủ tính (A-233); trống khi khách sạn chưa có ngày hệ thống.</summary>
    public TimeMarksDTO? TimeMarks { get; set; }
}
