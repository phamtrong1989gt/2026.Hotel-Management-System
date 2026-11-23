namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// DTO rút gọn của nguồn đặt phòng cho gói <c>categoryData.BookingStatuses</c> (<c>[CategorySql(DtoTypeName = "MinBookingStatusDTO")]</c>) — ô chọn nguồn đặt phòng ở module khác (Reservation của MOD-06; R-01-04-7, VW-10).
/// Gói giữ MỌI bản ghi, kể cả Ngừng sử dụng, để dữ liệu lịch sử vẫn tra được tên; bên dùng tự ẩn <see cref="Status"/> = false khỏi ô chọn TẠO MỚI.
/// Không mang cột kiểm toán — màn quản trị dùng <see cref="BookingStatusDTO"/>.
/// </summary>
public class MinBookingStatusDTO
{
    /// <summary>Khoá chính.</summary>
    public int Id { get; set; }

    /// <summary>Mã nguồn đặt phòng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên nguồn đặt phòng.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false).</summary>
    public bool Status { get; set; }
}
