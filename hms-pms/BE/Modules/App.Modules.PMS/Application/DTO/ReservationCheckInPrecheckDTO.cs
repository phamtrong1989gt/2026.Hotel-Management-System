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
}
