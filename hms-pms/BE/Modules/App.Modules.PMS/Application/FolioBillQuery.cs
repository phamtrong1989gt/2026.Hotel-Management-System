namespace App.Modules.PMS.Application;

/// <summary>Truy vấn VW-22 (F-08-09 R-08-09-25): danh sách mã đơn (1..100) và dấu số dư; phân trang theo DC-14 (mặc định 50, tối đa 100).</summary>
/// <param name="ReservationIds">Mã đơn (rỗng hoặc quá 100 bị từ chối; đơn của khách sạn khác không tạo dòng).</param>
/// <param name="BalanceSign"><c>NonZero</c> · <c>Positive</c> · <c>Negative</c>; trống = mọi bill. Kết hợp với danh sách đơn bằng «và».</param>
/// <param name="PageIndex">Trang (từ 1).</param>
/// <param name="PageSize">Cỡ trang.</param>
public sealed record FolioBillQuery(IReadOnlyCollection<int> ReservationIds, string? BalanceSign = null, int PageIndex = 1, int PageSize = FolioRules.DefaultPageSize);
