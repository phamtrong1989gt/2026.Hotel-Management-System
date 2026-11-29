namespace App.Modules.PMS.Application.DTO;

/// <summary>Một nhóm nguồn khách ĐANG SỬ DỤNG của khách sạn của vai trò cho ô chọn của hộp đối tác (<c>SearchGroups</c>; R-03-02-3).</summary>
public class PartnerSourceGroupOptionDTO
{
    /// <summary>Id nhóm (giá trị <c>partnerGroupId</c>).</summary>
    public int Id { get; set; }

    /// <summary>Mã nhóm.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên nhóm.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Nhãn hiện ở ô chọn: «Mã - Tên».</summary>
    public string DisplayName { get; set; } = string.Empty;
}
