using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh tìm danh sách công nợ đối tác (GET SearchPaged; M1 — R-08-11-42): ô tìm ở tiêu đề cột Mã / Tên (UI-08-11-3); KHÔNG nhận <c>HotelId</c>.</summary>
public class PartnerDebtSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Mã đối tác chứa chuỗi (không phân biệt hoa thường); trống = tất cả.</summary>
    public string? Code { get; set; }

    /// <summary>Tên đối tác chứa chuỗi (không phân biệt hoa thường); trống = tất cả.</summary>
    public string? Name { get; set; }
}
