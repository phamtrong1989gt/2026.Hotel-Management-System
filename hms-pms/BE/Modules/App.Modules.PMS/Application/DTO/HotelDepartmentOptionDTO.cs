namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Một đơn vị chọn được cho ô «Đơn vị / Mã» (GET SearchDepartments — PRD Hotel 5.8): <see cref="Code"/> là giá trị của ô (lệnh mang Code), <see cref="Name"/> điền sẵn Tên khách sạn, <see cref="DepartmentId"/> chỉ để hiển thị / đối chiếu.
/// Không lộ cột nào khác của đơn vị.
/// </summary>
public class HotelDepartmentOptionDTO
{
    /// <summary>Mã đơn vị (= giá trị ô, = Code khách sạn).</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên đơn vị (điền sẵn Tên khách sạn, sửa được).</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Id đơn vị ở lõi (<c>adm.Department.Id</c>).</summary>
    public int DepartmentId { get; set; }
}
