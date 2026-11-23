using App.Modules.PMS.Application.RoomChange;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả GATE-08 của MỘT phòng (POST CheckGate; R-02-05-36): Hợp lệ / Cảnh báo / Chặn kèm thông điệp của bên đăng ký.</summary>
public class RoomGateItemDTO
{
    /// <summary>Id phòng.</summary>
    public int RoomId { get; set; }

    /// <summary>Mã phòng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Mức Hợp lệ / Cảnh báo / Chặn.</summary>
    public ERoomGateVerdict Verdict { get; set; }

    /// <summary>Thông điệp của bên đăng ký; rỗng khi Hợp lệ.</summary>
    public string Message { get; set; } = string.Empty;
}
