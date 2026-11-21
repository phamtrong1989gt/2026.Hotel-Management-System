namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// DTO rút gọn của hạng khách cho gói <c>categoryData.GuestClasses</c> (<c>[CategorySql(DtoTypeName = "MinGuestClassDTO")]</c>) — ô chọn hạng ở module khác (R-01-02-7, VW-10).
/// Gói giữ MỌI bản ghi, kể cả Ngừng sử dụng, để dữ liệu lịch sử vẫn tra được tên; bên dùng tự ẩn <see cref="Status"/> = false khỏi ô chọn TẠO MỚI (decisions #8).
/// Không mang cột kiểm toán — màn quản trị dùng <see cref="GuestClassDTO"/>.
/// </summary>
public class MinGuestClassDTO
{
    /// <summary>Khoá chính.</summary>
    public int Id { get; set; }

    /// <summary>Mã hạng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên hạng.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Cờ nổi bật — công bố cho MOD-06 hiện banner (R-01-02-12).</summary>
    public bool IsHighlighted { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false).</summary>
    public bool Status { get; set; }
}
