using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Bộ lọc VW-12 (F-09-06 R-09-06-55). Không có <c>HotelId</c> — khách sạn của vai trò (A-83).</summary>
public sealed class EInvoiceReportQuery
{
    /// <summary>Số mã đơn tối đa mỗi lần hỏi (R-09-06-55).</summary>
    public const int MaxReservationIds = 100;

    /// <summary>Từ ngày lập pháp lý (tính cả).</summary>
    public DateOnly? LegalInvoiceDateFrom { get; init; }

    /// <summary>Đến ngày lập pháp lý (tính cả).</summary>
    public DateOnly? LegalInvoiceDateTo { get; init; }

    /// <summary>Trạng thái (rỗng = không lọc).</summary>
    public IReadOnlyList<EInvoiceStatus> Statuses { get; init; } = [];

    /// <summary>Mã đơn (rỗng = không lọc; tối đa <see cref="MaxReservationIds"/>).</summary>
    public IReadOnlyList<int> ReservationIds { get; init; } = [];

    /// <summary>Trang (từ 1).</summary>
    public int PageIndex { get; init; } = 1;

    /// <summary>Cỡ trang (DC-14; kẹp 1…100).</summary>
    public int PageSize { get; init; } = 20;
}
