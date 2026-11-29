namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả các lệnh khách trong phòng (F-06-09). <see cref="Outcome"/> = Created / Existing / Duplicate khi thêm khách mới; <see cref="CandidateIds"/> là ứng viên trùng (KHÔNG gán). <see cref="Messages"/>: nhắc / lỗi CMD-09 không hoàn tác việc thêm khách.</summary>
public class ReservationGuestSaveResultDTO : ICommandRequestResult
{
    public int ReservationRoomId { get; set; }
    public int? ReservationRoomCustomerId { get; set; }
    public int? CustomerId { get; set; }
    public string? Outcome { get; set; }
    public bool NameMismatch { get; set; }
    public List<int> CandidateIds { get; set; } = [];
    public List<string> Messages { get; set; } = [];
    public bool IsDuplicate { get; set; }
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;
}
