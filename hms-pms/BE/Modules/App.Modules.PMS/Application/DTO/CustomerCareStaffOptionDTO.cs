namespace App.Modules.PMS.Application.DTO;

/// <summary>Một nhân viên cho ô chọn «Nhân viên chăm sóc» — CHỈ Id và tên hiển thị (không email, không điện thoại).</summary>
public class CustomerCareStaffOptionDTO
{
    /// <summary>Id người dùng của lõi.</summary>
    public int Id { get; set; }

    /// <summary>Tên hiển thị.</summary>
    public string DisplayName { get; set; } = string.Empty;
}
