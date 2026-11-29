using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Khách ở ô tìm của người đặt / gán khách (VW-09, tối đa 20, chưa ẩn danh hoá; số giấy tờ đầy đủ như MOD-03 lưu, D90).</summary>
public class ReservationCustomerOptionDTO
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? IdentificationCard { get; set; }
    public EIdentificationType? IdentificationType { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public DateTime? Birthday { get; set; }
    public ESex? Sex { get; set; }
    public int? NationalityId { get; set; }
}
