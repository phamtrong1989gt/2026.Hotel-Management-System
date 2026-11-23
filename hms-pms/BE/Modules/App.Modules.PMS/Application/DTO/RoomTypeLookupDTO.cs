namespace App.Modules.PMS.Application.DTO;

/// <summary>Một loại phòng rút gọn cho ô lọc / ô chọn Loại phòng của màn Phòng và hộp hàng loạt «Đổi loại phòng» (<c>DisplayName</c> = «Mã - Tên»; hộp Thêm / Sửa / hàng loạt chỉ nhận loại đang Sử dụng — R-02-05-5).</summary>
public class RoomTypeLookupDTO
{
    /// <summary>Id loại phòng.</summary>
    public int Id { get; set; }

    /// <summary>Mã loại phòng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên loại phòng.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Chữ hiển thị «Mã - Tên».</summary>
    public string DisplayName { get; set; } = string.Empty;
}
