using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh tìm cảnh báo vận hành (M7, F-14-06 R-14-06-18…20): khoảng ngày bắt buộc, loại cảnh báo (sáu giá trị), chip «Chỉ cảnh báo cao». Lọc dựng TAY ở dịch vụ.</summary>
public class NotificationAlertSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Từ ngày (yyyy-MM-dd).</summary>
    [SearchIgnore]
    public string? FromDate { get; set; }

    /// <summary>Đến ngày (yyyy-MM-dd).</summary>
    [SearchIgnore]
    public string? ToDate { get; set; }

    /// <summary>Loại cảnh báo (chuỗi mã).</summary>
    [SearchIgnore]
    public string? TriggerCode { get; set; }

    /// <summary>Chỉ cảnh báo cao.</summary>
    [SearchIgnore]
    public bool? OnlyHighAlert { get; set; }
}
