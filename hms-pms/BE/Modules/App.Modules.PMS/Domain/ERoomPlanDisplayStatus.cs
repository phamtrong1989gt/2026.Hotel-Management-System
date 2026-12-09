using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Chín trạng thái HIỂN THỊ của ô phòng trên Sơ đồ phòng theo thứ tự ưu tiên (MOD-05 · R-05-01-13, R-05-02-9; chú giải chín màu R-05-02-22). Kết quả TÍNH khi đọc — KHÔNG lưu (A-45).
/// Bốn giá trị đầu lấy từ trạng thái nền; phòng Trống thì hiển thị theo <see cref="EHousekeepingStatus"/> của phòng.
/// </summary>
public enum ERoomPlanDisplayStatus : byte
{
    /// <summary>Hỏng (khoá phòng hiệu lực tại D).</summary>
    [Display(Name = "Hỏng")]
    OutOfOrder = 0,

    /// <summary>Sắp trả.</summary>
    [Display(Name = "Sắp trả")]
    DueOut = 1,

    /// <summary>Đang ở.</summary>
    [Display(Name = "Đang ở")]
    Occupied = 2,

    /// <summary>Đã đặt.</summary>
    [Display(Name = "Đã đặt")]
    Reserved = 3,

    /// <summary>Trống và Bẩn.</summary>
    [Display(Name = "Bẩn")]
    Dirty = 4,

    /// <summary>Trống và Đang dọn.</summary>
    [Display(Name = "Đang dọn")]
    Cleaning = 5,

    /// <summary>Trống và Đã dọn sạch.</summary>
    [Display(Name = "Trống sạch")]
    Clean = 6,

    /// <summary>Trống và Đã kiểm tra.</summary>
    [Display(Name = "Đã kiểm")]
    Inspected = 7,

    /// <summary>Trống và Không làm phiền.</summary>
    [Display(Name = "Không làm phiền")]
    DoNotDisturb = 8,
}
