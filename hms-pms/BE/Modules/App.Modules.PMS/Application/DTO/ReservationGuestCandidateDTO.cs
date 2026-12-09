using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Tóm tắt MỘT hồ sơ khách ứng viên trùng khi thêm khách mới (R-06-09-10 / -11, dev 2026-12-03 GAP-1): đủ để chọn hồ sơ — họ tên, số giấy tờ đầy đủ (D90, luồng khách trong phòng), loại, quốc tịch, liên hệ.</summary>
public class ReservationGuestCandidateDTO
{
    public int Id { get; set; }
    public string? FullName { get; set; }
    public string? IdentificationCard { get; set; }
    public EIdentificationType? IdentificationType { get; set; }
    public int? NationalityId { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public DateTime? Birthday { get; set; }
}
