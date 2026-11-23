namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// DTO rút gọn của loại phòng — dành cho API CÓ PHẠM VI nạp ô chọn loại phòng của module Phòng / Đặt phòng / Bảng giá (làm cùng module dùng). KHÔNG dùng cho <c>categoryData</c>: entity THEO KHÁCH SẠN không được cache danh mục (A-84 mục 3, cache lõi khoá theo TÊN KIỂU, dùng chung mọi khách sạn).
/// Giữ MỌI bản ghi kể cả Ngừng sử dụng để dữ liệu lịch sử vẫn tra được tên — bên dùng tự ẩn <see cref="Status"/> = false khi TẠO MỚI (R-02-04-14). Không mang cột kiểm toán — màn quản trị dùng <see cref="RoomTypeDTO"/>.
/// </summary>
public class MinRoomTypeDTO
{
    /// <summary>Khoá chính.</summary>
    public int Id { get; set; }

    /// <summary>Mã loại phòng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên loại phòng.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Sức chứa mặc định (1..20) — module Đặt phòng điền sẵn số khách mỗi phòng theo giá trị này.</summary>
    public int GuestNumber { get; set; }

    /// <summary>Thứ tự hiển thị (0..9999).</summary>
    public int Order { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false).</summary>
    public bool Status { get; set; }
}
