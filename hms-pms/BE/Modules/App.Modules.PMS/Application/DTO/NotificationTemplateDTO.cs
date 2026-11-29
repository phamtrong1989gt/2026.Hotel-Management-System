using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Mẫu thông báo trả cho giao diện (KHÔNG có <c>HotelId</c> — client không cần / không gửi).</summary>
public class NotificationTemplateDTO
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>Mã.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Loại thông báo.</summary>
    public ENotificationTriggerCode TriggerCode { get; set; }

    /// <summary>Kênh.</summary>
    public ENotificationChannel Channel { get; set; }

    /// <summary>Tiêu đề (SMS trống).</summary>
    public string? Subject { get; set; }

    /// <summary>Nội dung. Danh sách (SearchPaged) KHÔNG trả — luôn null (tới 20000 ký tự mỗi dòng, lưới không hiện); GetById / Create / Edit / Delete trả đủ.</summary>
    public string? BodyTemplate { get; set; }

    /// <summary>Hoạt động.</summary>
    public bool IsActive { get; set; }

    /// <summary>Phiên bản hàng đã nạp — gửi lại nguyên khi Sửa (R-14-01-17); không hiển thị.</summary>
    public byte[] RowVersion { get; set; } = [];

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Thông tin người tạo.</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Ngày sửa.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa.</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Thông tin người sửa.</summary>
    public MinApplicationUserDTO? UpdatedUserObject { get; set; }
}
