namespace App.Modules.PMS.Application.DTO;

/// <summary>Đối tác mặc định (<c>Partner.IsDefault</c>, «Khách lẻ») trong ngữ cảnh form tạo đơn: form điền sẵn nhóm đối tác + đối tác (dev chốt 2026-12-03 — nhóm chọn trước).</summary>
public class ReservationDefaultPartnerDTO
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int PartnerGroupId { get; set; }
    /// <summary>Tên nhóm đối tác của đối tác mặc định — ô Nhóm đối tác (ô tìm, CHỈ tên — review Tạo đơn #10 / #13) hiện đúng tên dù nhóm ngoài danh sách ban đầu.</summary>
    public string? PartnerGroupName { get; set; }
}
