using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Common;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Quy tắc thông báo (MOD-14 · F-14-02, module #43): cho (loại thông báo, kênh) chọn mẫu và, với bốn loại mốc, số nhắc trước và giờ gửi. Model + repository do module Mẫu thông báo (#42) tạo để đếm quy tắc trỏ tới mẫu
/// (R-14-01-13, R-14-01-14, R-14-01-37, DC-12; luật B1–B2); #43 dùng lại.
/// Entity THEO KHÁCH SẠN (H1, A-101). Cột theo <c>_architecture/sql-table/NotificationRule.sql</c>; các CHECK nằm ở CSDL. Sắp mặc định của danh sách: loại, kênh rồi Id (R-14-02-29).
/// </summary>
public class NotificationRule : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    [SearchDefaultSort(order: 3, direction: "asc")]
    public int Id { get; set; }

    /// <summary>Khách sạn — bất biến sau khi tạo.</summary>
    public int HotelId { get; set; }

    /// <summary>Loại thông báo — CHUỖI mã (14 loại của MOD-14, xem <see cref="NotificationTriggerCodes"/>, hoặc loại mốc của module khác — BR-M14-068) nên không ép enum.</summary>
    [MaxLength(50)]
    [SearchDefaultSort(order: 1, direction: "asc")]
    public string TriggerCode { get; set; } = string.Empty;

    /// <summary>Kênh; trống chỉ ở dòng đăng ký loại mốc của module khác (BR-M14-068).</summary>
    [SearchDefaultSort(order: 2, direction: "asc")]
    public ENotificationChannel? Channel { get; set; }

    /// <summary>Mẫu được dùng (<c>NotificationTemplate.Id</c>, không khoá ngoại vật lý); trống cùng lúc với <see cref="Channel"/>.</summary>
    public int? TemplateId { get; set; }

    /// <summary>Số nhắc trước (ngày hoặc phút theo loại) — chỉ bốn loại mốc (BR-M14-023).</summary>
    public int? LeadOffset { get; set; }

    /// <summary>Giờ gửi HH:mm UTC+7 (cột <c>time(0)</c>) — chỉ <c>CHECKIN_REMINDER</c> và <c>BIRTHDAY_GREETING</c> (BR-M14-024).</summary>
    public TimeOnly? SendAtTime { get; set; }

    /// <summary>Đang hoạt động.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Ngày tạo (UTC+7).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (<c>0</c> = Hệ thống, A-59).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }
}
