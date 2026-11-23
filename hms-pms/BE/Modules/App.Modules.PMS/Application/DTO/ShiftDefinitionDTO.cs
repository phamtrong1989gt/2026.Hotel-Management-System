using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// DTO đầy đủ của ca (SearchPaged · GetById · kết quả lệnh ghi · Export) — phẳng, ánh xạ từ <c>ShiftDefinition</c>, KHÔNG có <c>HotelId</c> (khách sạn do máy chủ suy từ vai trò — R-10-09-2).
/// Hai cột TÍNH RA (KHÔNG lưu): <see cref="IsOvernight"/> (R-10-09-7) và <see cref="UsedCount"/> (R-10-09-12). Giờ là chuỗi «HH:mm» (giờ Việt Nam UTC+7). <see cref="UpdatedDate"/> KHÔNG null — giao diện giữ NGUYÊN chuỗi này làm <c>ExpectedUpdatedDate</c> (R-10-09-16).
/// Người tạo / người sửa gắn qua <c>IUserMappingService</c> (<see cref="MinApplicationUserDTO"/> — chỉ Id + tên hiển thị + ảnh, không lộ email / điện thoại).
/// </summary>
public class ShiftDefinitionDTO
{
    /// <summary>Khoá chính.</summary>
    public int Id { get; set; }

    /// <summary>Tên ca.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Giờ bắt đầu «HH:mm».</summary>
    public string StartTime { get; set; } = string.Empty;

    /// <summary>Giờ kết thúc «HH:mm».</summary>
    public string EndTime { get; set; } = string.Empty;

    /// <summary>Đang dùng (true) / Ngừng dùng (false).</summary>
    public bool IsActive { get; set; }

    /// <summary>Thứ tự 0..9999.</summary>
    public int Order { get; set; }

    /// <summary>TÍNH RA: ca qua nửa đêm — giờ kết thúc nhỏ hơn giờ bắt đầu (R-10-09-7).</summary>
    public bool IsOvernight { get; set; }

    /// <summary>TÍNH RA: số ca làm việc CÙNG khách sạn đã chọn ca này, kể cả ca đã đóng (R-10-09-12).</summary>
    public int UsedCount { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (Id).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Người tạo (tên hiển thị).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Thời điểm ghi gần nhất — bằng <see cref="CreatedDate"/> khi mới tạo; là mốc <c>ExpectedUpdatedDate</c> của khoá lạc quan.</summary>
    public DateTime UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất (Id); trống cho tới lần ghi đầu tiên sau khi tạo.</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Người sửa gần nhất (tên hiển thị).</summary>
    public MinApplicationUserDTO? UpdatedUserObject { get; set; }
}
