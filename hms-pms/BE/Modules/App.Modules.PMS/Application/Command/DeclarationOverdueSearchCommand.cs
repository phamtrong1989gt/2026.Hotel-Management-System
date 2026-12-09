using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh tìm của màn Nhắc khai báo quá hạn (M12 — R-07-04-13): tình trạng hạn, loại khách, khoảng ngày đến (mặc định trống = mọi ngày), chuỗi tìm.</summary>
public class DeclarationOverdueSearchCommand : BaseSearchPagedCommand
{
    /// <summary>Tình trạng hạn: 0 Quá hạn (mặc định) · 1 Còn hạn · 2 Chưa xác định hạn · 3 Tất cả chưa khai báo.</summary>
    public byte? DeadlineState { get; set; }

    /// <summary>Loại khách: 0 Việt Nam · 1 Nước ngoài · 2 Chưa có khách; trống = Tất cả.</summary>
    public byte? GuestKind { get; set; }

    /// <summary>Từ ngày đến.</summary>
    public DateTime? ArrivalDateFrom { get; set; }

    /// <summary>Đến ngày đến.</summary>
    public DateTime? ArrivalDateTo { get; set; }

    /// <summary>Chuỗi tìm ở họ tên hoặc mã đặt phòng.</summary>
    [MaxLength(100, ErrorMessage = "Ô tìm tối đa 100 ký tự")]
    public string? Keyword { get; set; }
}
