namespace App.Modules.PMS.Application.DTO;

/// <summary>(A-146) Một mục ô chọn nhóm nguồn khách của khách sạn đang làm việc (<c>SearchPartnerGroups</c>); <see cref="Status"/> = false là nhóm đã Ngừng (FE hiện «(Ngừng)», không cho chọn mới).</summary>
public class ReservationPartnerGroupOptionDTO
{
    /// <summary>Id nhóm nguồn khách.</summary>
    public int Id { get; set; }

    /// <summary>Mã nhóm.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên nhóm.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Đang Sử dụng.</summary>
    public bool Status { get; set; }
}
