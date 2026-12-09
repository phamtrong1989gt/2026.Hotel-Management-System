using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm nhật ký gửi (M1, F-14-04 R-14-04-51, 52): khoảng ngày BẮT BUỘC (chuỗi yyyy-MM-dd — máy chủ trả «Ngày không hợp lệ»), Loại / Kênh / Trạng thái / Lý do, ô tìm ≥ 3 ký tự. Lọc dựng TAY ở dịch vụ (không SearchBuilder) ⇒ mọi thuộc tính [SearchIgnore].
/// </summary>
public class NotificationLogSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Từ ngày (yyyy-MM-dd).</summary>
    [SearchIgnore]
    public string? FromDate { get; set; }

    /// <summary>Đến ngày (yyyy-MM-dd, tính tới 23:59:59).</summary>
    [SearchIgnore]
    public string? ToDate { get; set; }

    /// <summary>Loại thông báo (chuỗi mã SRS, vd <c>EV-01</c>).</summary>
    [SearchIgnore]
    public string? TriggerCode { get; set; }

    /// <summary>Kênh.</summary>
    [SearchIgnore]
    public ENotificationChannel? Channel { get; set; }

    /// <summary>Trạng thái.</summary>
    [SearchIgnore]
    public ENotificationLogStatus? Status { get; set; }

    /// <summary>Mã lý do.</summary>
    [SearchIgnore]
    public string? ReasonCode { get; set; }

    /// <summary>Tìm theo địa chỉ nhận (chứa) hoặc mã đặt phòng (bằng).</summary>
    [SearchIgnore]
    public string? SearchText { get; set; }
}
