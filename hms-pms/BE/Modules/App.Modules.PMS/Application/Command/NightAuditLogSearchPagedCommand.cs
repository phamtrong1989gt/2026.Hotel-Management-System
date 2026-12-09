using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh tìm nhật ký đóng ngày (GET SearchPaged / CountByAction; F-11-04 R-11-04-18…20): khoảng ngày theo <c>Date</c> (một đầu được) và Loại (trống = Tất cả; 0 / 1 / 2).</summary>
public class NightAuditLogSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Từ ngày (theo <c>Date</c>, gồm đầu mút).</summary>
    public DateTime? FromDate { get; set; }

    /// <summary>Đến ngày (theo <c>Date</c>, gồm đầu mút).</summary>
    public DateTime? ToDate { get; set; }

    /// <summary>Loại: 0 Đóng ngày · 1 Mở lại ngày · 2 Sửa ngày hệ thống; trống = Tất cả; khác ⇒ «Bộ lọc không hợp lệ.».</summary>
    public int? ActionFilter { get; set; }
}
