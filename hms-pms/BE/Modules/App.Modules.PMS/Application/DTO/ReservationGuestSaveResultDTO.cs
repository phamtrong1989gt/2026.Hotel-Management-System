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

    /// <summary>Tóm tắt ứng viên trùng (dev 2026-12-03 GAP-1, R-06-09-10 / -11): cùng thứ tự <see cref="CandidateIds"/>; Existing ⇒ đúng hồ sơ đã có. Hồ sơ khác khách sạn / không còn không có ở đây.</summary>
    public List<ReservationGuestCandidateDTO> Candidates { get; set; } = [];
    public List<string> Messages { get; set; } = [];
    public bool IsDuplicate { get; set; }
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;
}
