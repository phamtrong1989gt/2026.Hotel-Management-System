namespace App.Modules.PMS.Application;

/// <summary>Tham số VW-20 «Thu công nợ đối tác» cho MOD-15 (R-08-11-43…46).</summary>
/// <param name="PartnerId">Đối tác (cùng khách sạn).</param>
/// <param name="AsOfDate">Ngày D; trống hoặc sau ngày hệ thống ⇒ ngày hệ thống (R-08-11-44).</param>
/// <param name="ReservationIds">Lọc dòng phần còn nợ theo ≤ 100 mã đơn (null = không lọc; rỗng ⇒ từ chối — R-08-11-45).</param>
/// <param name="FromDate">Lọc phiếu từ ngày (gồm đầu mút — R-08-11-46).</param>
/// <param name="ToDate">Lọc phiếu đến ngày (gồm đầu mút).</param>
/// <param name="PageIndex">Trang dòng phần còn nợ (từ 1).</param>
/// <param name="PageSize">Cỡ trang (50, tối đa 100 — DC-14).</param>
public sealed record PartnerDebtViewQuery(int PartnerId, DateTime? AsOfDate = null, IReadOnlyCollection<int>? ReservationIds = null, DateTime? FromDate = null, DateTime? ToDate = null,
    int PageIndex = 1, int PageSize = PartnerReceiptRules.DefaultPageSize);
