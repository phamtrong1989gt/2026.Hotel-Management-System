namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// DTO rút gọn của hình thức thanh toán cho Ô CHỌN ở module khác (Reservation của MOD-06; R-01-07-7, R-01-07-12, R-01-07-17, VW-10) — nạp qua API CÓ PHẠM VI khách sạn do module dùng mở (MOD-06 chưa sinh), KHÔNG qua <c>categoryData</c> (A-84 mục 4, A-97).
/// Danh sách trả MỌI bản ghi của khách sạn, kể cả Ngừng sử dụng, để dữ liệu lịch sử vẫn tra được tên; bên dùng tự ẩn <see cref="Status"/> = false khỏi ô chọn TẠO MỚI.
/// Không mang cột kiểm toán — màn quản trị dùng <see cref="PaymentDTO"/>.
/// </summary>
public class MinPaymentDTO
{
    /// <summary>Khoá chính.</summary>
    public int Id { get; set; }

    /// <summary>Mã hình thức thanh toán.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên hình thức thanh toán.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false).</summary>
    public bool Status { get; set; }
}
