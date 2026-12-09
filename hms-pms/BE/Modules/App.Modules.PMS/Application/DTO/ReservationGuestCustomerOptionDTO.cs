using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Mục của ô «Chọn khách có sẵn» trong phòng (R-06-09-5, dev 2026-12-03 GAP-1b): quyền <c>ManageGuest</c> (luồng khách trong phòng được thấy số giấy tờ ĐẦY ĐỦ — D90), khác ô người đặt (quyền Index, A-109).
/// <see cref="Label"/> = «Họ tên · số giấy tờ · điện thoại» để phân biệt người trùng tên (ô chọn của lõi chỉ hiện một trường).
/// </summary>
public class ReservationGuestCustomerOptionDTO
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? IdentificationCard { get; set; }
    public EIdentificationType? IdentificationType { get; set; }
    public int? NationalityId { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string Label { get; set; } = string.Empty;
}
