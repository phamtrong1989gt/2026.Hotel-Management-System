namespace App.Modules.PMS.Application.DTO;

/// <summary>Một người có ca ở khách sạn đang làm việc, cho ô lọc «Người dùng» / «Chủ ca» — CHỈ mã và tên hiển thị (không tài khoản, không ảnh).</summary>
public class ShiftUserLookupDTO
{
    /// <summary>Id người dùng.</summary>
    public int Id { get; set; }

    /// <summary>Tên hiển thị.</summary>
    public string DisplayName { get; set; } = string.Empty;
}
