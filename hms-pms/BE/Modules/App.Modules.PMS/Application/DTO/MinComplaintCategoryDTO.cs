namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// DTO rút gọn của loại khiếu nại cho Ô CHỌN ở module khác (Complaint của MOD-13; R-01-06-7, R-01-06-15, VW-10) — nạp qua API CÓ PHẠM VI khách sạn do module dùng mở (MOD-13 chưa sinh), KHÔNG qua <c>categoryData</c> (A-84 mục 4, A-97).
/// Danh sách trả MỌI bản ghi của khách sạn, kể cả Ngừng sử dụng, để dữ liệu lịch sử vẫn tra được tên; bên dùng tự ẩn <see cref="Status"/> = false khỏi ô chọn GHI MỚI khiếu nại.
/// Không mang cột kiểm toán — màn quản trị dùng <see cref="ComplaintCategoryDTO"/>.
/// </summary>
public class MinComplaintCategoryDTO
{
    /// <summary>Khoá chính.</summary>
    public int Id { get; set; }

    /// <summary>Mã loại khiếu nại.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên loại khiếu nại.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false).</summary>
    public bool Status { get; set; }
}
