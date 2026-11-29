namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// DTO rút gọn của đơn vị tính cho Ô CHỌN / ô lọc ở module khác (Service / Product của MOD-02; VW-10; R-01-03-7, R-01-03-18) — nạp qua API CÓ PHẠM VI khách sạn (<c>Product/SearchUnits</c>, <c>Service/SearchUnits</c>), KHÔNG qua <c>categoryData</c> (A-84 mục 4, A-97).
/// Danh sách trả MỌI bản ghi của khách sạn, kể cả Ngừng sử dụng, để dữ liệu lịch sử vẫn tra được tên và lọc được; bên dùng tự ẩn <see cref="Status"/> = false khỏi ô chọn TẠO MỚI (decisions #11).
/// Không mang cột kiểm toán — màn quản trị dùng <see cref="UnitDTO"/>.
/// </summary>
public class MinUnitDTO
{
    /// <summary>Khoá chính.</summary>
    public int Id { get; set; }

    /// <summary>Mã đơn vị tính.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên đơn vị tính.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false).</summary>
    public bool Status { get; set; }
}
