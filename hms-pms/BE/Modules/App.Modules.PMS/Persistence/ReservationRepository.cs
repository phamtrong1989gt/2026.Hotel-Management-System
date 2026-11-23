using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IReservationRepository"/> trên database Operational (<see cref="RoutedEntityRepository{T, TRepo}"/>). Chỉ có truy vấn đếm theo nguồn đặt phòng — MOD-06 thêm khi sinh module Đặt phòng (không ghi đè phần đã có).
/// </summary>
public class ReservationRepository : RoutedEntityRepository<Reservation, IReservationRepository>, IReservationRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    public ReservationRepository(DbContext context, IMemoryCache cache) : base(context, cache)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY (<c>CountByKeyAsync</c> của lõi) trên <c>BookingStatusId</c> có chỉ mục <c>IX_Reservation_BookingStatusId</c>; hàng NULL bị loại trước khi gom nhóm nên khoá không NULL.</remarks>
    public Task<Dictionary<int, int>> CountByBookingStatusAsync(IReadOnlyCollection<int> bookingStatusIds, CancellationToken ct = default)
    {
        var ids = bookingStatusIds.ToList();
        return _context.Set<Reservation>()
            .Where(x => x.BookingStatusId != null && ids.Contains(x.BookingStatusId.Value))
            .CountByKeyAsync(x => x.BookingStatusId!.Value, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY (<c>CountByKeyAsync</c> của lõi) trên <c>PartnerGroupId</c> (chỉ mục <c>IX_Reservation_PartnerGroupId</c>). Repository thường (Reservation chưa <c>IHotelScoped</c>): Id nhóm đã được nạp qua repository CÓ PHẠM VI của PartnerGroup trước khi đếm nên không lộ chéo khách sạn.</remarks>
    public Task<Dictionary<int, int>> CountByPartnerGroupAsync(IReadOnlyCollection<int> partnerGroupIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(partnerGroupIds);
        var ids = partnerGroupIds.Distinct().ToList();
        if (ids.Count == 0) return Task.FromResult(new Dictionary<int, int>());

        return _context.Set<Reservation>().Where(x => ids.Contains(x.PartnerGroupId)).CountByKeyAsync(x => x.PartnerGroupId, ct);
    }
}
