namespace App.Modules.PMS.Application.DTO;

/// <summary>Đối tác ở ô chọn của form tạo đơn và bộ lọc danh sách (R-06-02-5): kèm nhóm nguồn khách, điện thoại, email để hiện ở ô chỉ đọc.</summary>
public class ReservationPartnerOptionDTO
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool Status { get; set; }
    public int PartnerGroupId { get; set; }
    public string? PartnerGroupName { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
}
