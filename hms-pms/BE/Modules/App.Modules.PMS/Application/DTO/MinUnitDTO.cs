namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// DTO rút gọn của đơn vị tính cho gói <c>categoryData.Units</c> (<c>[CategorySql(DtoTypeName = "MinUnitDTO")]</c>) — ô chọn đơn vị tính ở module khác (Service / Product của MOD-02; R-01-03-7, VW-10).
/// Gói giữ MỌI bản ghi, kể cả Ngừng sử dụng, để dữ liệu lịch sử vẫn tra được tên; bên dùng tự ẩn <see cref="Status"/> = false khỏi ô chọn TẠO MỚI (decisions #11).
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
