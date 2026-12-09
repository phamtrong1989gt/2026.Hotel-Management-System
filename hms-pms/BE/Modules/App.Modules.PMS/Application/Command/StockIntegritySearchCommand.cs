using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Tham số tab Kiểm toàn vẹn kho M7 (F-12-05 R-12-05-38): Ngày kiểm (≤ ngày hệ thống; trống = ngày hệ thống; chỉ dùng cho NA-21 và NA-29) · Mã kiểm (NA-21 · NA-27 · NA-28 · NA-29; trống = tất cả).
/// </summary>
public class StockIntegritySearchCommand : BaseSearchPagedCommand
{
    /// <summary>Ngày kiểm.</summary>
    public DateOnly? Date { get; set; }

    /// <summary>Mã kiểm.</summary>
    public string? CheckCode { get; set; }
}
