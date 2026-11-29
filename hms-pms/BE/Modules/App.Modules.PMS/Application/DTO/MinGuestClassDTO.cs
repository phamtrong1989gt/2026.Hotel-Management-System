namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// DTO rút gọn của hạng khách cho Ô CHỌN / ô lọc ở module khác (VW-10; R-01-02-7, R-01-02-18) — nạp qua API CÓ PHẠM VI khách sạn (vd <c>Customer/SearchGuestClasses</c>), KHÔNG qua <c>categoryData</c> (A-84 mục 4, A-97).
/// Danh sách trả MỌI bản ghi của khách sạn, kể cả Ngừng sử dụng, để dữ liệu lịch sử vẫn tra được tên; bên dùng tự ẩn <see cref="Status"/> = false khỏi ô chọn TẠO MỚI (decisions #8).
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
