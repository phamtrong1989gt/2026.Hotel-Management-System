using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Common;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Mẫu thông báo (MOD-14 · F-14-01) — tiêu đề và nội dung có biến <c>{{Tên}}</c> cho MỘT loại thông báo và MỘT kênh; thuộc đúng MỘT khách sạn (H1, A-101, R-14-01-1).
/// Bảng <c>dbo.NotificationTemplate</c> (<c>_architecture/sql-table/NotificationTemplate.sql</c>; các CHECK nằm ở CSDL). Duy nhất (<c>HotelId</c>, <c>Code</c>) (R-14-01-3).
/// KHÔNG <c>[CategorySql]</c> / cache danh mục (A-84 mục 4, A-97).
/// </summary>
public class NotificationTemplate : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    [SearchDefaultSort(order: 2, direction: "desc")]
    public int Id { get; set; }

    /// <summary>Khách sạn — máy chủ gán từ vai trò đang dùng, bất biến (R-14-01-1).</summary>
    public int HotelId { get; set; }

    /// <summary>Mã mẫu, chữ hoa / số / gạch dưới, không đổi sau khi tạo (R-14-01-2) — script nạp mẫu mặc định tìm theo (HotelId, Code).</summary>
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên mẫu, không duy nhất (R-14-01-4).</summary>
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Loại thông báo, không đổi sau khi tạo (R-14-01-5). CSDL lưu chuỗi mã (<see cref="NotificationTriggerCodes"/>).</summary>
    public ENotificationTriggerCode TriggerCode { get; set; }

    /// <summary>Kênh, phải thuộc kênh cho phép của loại; không đổi sau khi tạo (R-14-01-6).</summary>
    public ENotificationChannel Channel { get; set; }

    /// <summary>Tiêu đề một dòng; kênh SMS luôn NULL (R-14-01-7).</summary>
    [MaxLength(200)]
    public string? Subject { get; set; }

    /// <summary>Nội dung văn bản thuần; giới hạn độ dài theo kênh do máy chủ kiểm (R-14-01-8).</summary>
    public string BodyTemplate { get; set; } = string.Empty;

    /// <summary>Hoạt động (mặc định true khi thêm — R-14-01-13).</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Phiên bản hàng của CSDL — kiểm sửa đồng thời (R-14-01-17); cột nội bộ, không hiển thị.</summary>
    [Timestamp]
    public byte[] RowVersion { get; set; } = [];

    /// <summary>Ngày tạo (UTC+7).</summary>
    [SearchDefaultSort(order: 1, direction: "desc")]   // R-14-01-32: ngày tạo mới nhất trước, rồi Id giảm dần
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (<c>0</c> = Hệ thống, dữ liệu nạp bằng script — A-59).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }
}
