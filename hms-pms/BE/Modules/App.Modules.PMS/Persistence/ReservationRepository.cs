using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IReservationRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (H1, A-83 / A-84) — module Đặt phòng (#28) CHUYỂN <see cref="Reservation"/> từ mô hình chỉ đọc
/// sang entity có phạm vi (gate <c>HotelScopeArchitectureTests.OutstandingReadOnlyModels</c> yêu cầu). Bốn hàm đếm của module khác GIỮ chữ ký, nay chỉ đếm trong khách sạn của request (đúng với mọi người gọi: đối tượng đã
/// nạp qua repository có phạm vi). Truy vấn danh sách ở <c>.Search</c>, khoá hàng ở <c>.Locks</c>, bộ đếm mã đặt phòng ở <c>.Sequence</c>.
/// </summary>
public partial class ReservationRepository : HotelScopedRepository<Reservation, IReservationRepository>, IReservationRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public ReservationRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
        _lockHotelContext = hotelContext;
    }

    private readonly IHotelContext _lockHotelContext;

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY (<c>CountByKeyAsync</c> của lõi) trên <c>BookingStatusId</c> (chỉ mục <c>IX_Reservation_BookingStatusId</c>), xuất phát từ <c>ScopedQueryAsync</c>; <paramref name="hotelId"/> giữ làm điều kiện phụ (R-01-04-9, A-97). Hàng NULL bị loại trước khi gom nhóm.</remarks>
    public async Task<Dictionary<int, int>> CountByBookingStatusAsync(int hotelId, IReadOnlyCollection<int> bookingStatusIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(bookingStatusIds);
        var ids = bookingStatusIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed)
        if (ids.Count == 0) return [];

        return await query.AsNoTracking()
            .Where(x => x.HotelId == hotelId && x.BookingStatusId != null && ids.Contains(x.BookingStatusId.Value))
            .CountByKeyAsync(x => x.BookingStatusId!.Value, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY trên <c>PaymentId</c> (chỉ mục <c>IX_Reservation_PaymentId</c>), xuất phát từ <c>ScopedQueryAsync</c>; <paramref name="hotelId"/> giữ làm điều kiện phụ (R-01-07-8/9).</remarks>
    public async Task<Dictionary<int, int>> CountByPaymentAsync(int hotelId, IReadOnlyCollection<int> paymentIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(paymentIds);
        var ids = paymentIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);
        if (ids.Count == 0) return [];

        return await query.AsNoTracking()
            .Where(x => x.HotelId == hotelId && x.PaymentId != null && ids.Contains(x.PaymentId.Value))
            .CountByKeyAsync(x => x.PaymentId!.Value, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY trên <c>PartnerGroupId</c> (chỉ mục <c>IX_Reservation_PartnerGroupId</c>) của truy vấn đã lọc theo khách sạn (R-03-01-13, DC-12).</remarks>
    public async Task<Dictionary<int, int>> CountByPartnerGroupAsync(IReadOnlyCollection<int> partnerGroupIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(partnerGroupIds);
        var ids = partnerGroupIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);
        if (ids.Count == 0) return [];

        return await query.AsNoTracking().Where(x => ids.Contains(x.PartnerGroupId)).CountByKeyAsync(x => x.PartnerGroupId, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Đếm MỌI trạng thái (DC-12) trong khách sạn của request; Id đã được dịch vụ nạp qua repository đối tác có phạm vi khách sạn.</remarks>
    public async Task<Dictionary<int, int>> CountByPartnerAsync(IReadOnlyCollection<int> partnerIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(partnerIds);
        var ids = partnerIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);
        if (ids.Count == 0) return [];

        return await query.AsNoTracking().Where(x => ids.Contains(x.PartnerId)).CountByKeyAsync(x => x.PartnerId, ct);
    }

    /// <inheritdoc />
    public Task<Dictionary<int, int>> CountOpenByPaymentAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
        => CountOpenAsync(ids, x => x.PaymentId != null && ids.Contains(x.PaymentId.Value), x => x.PaymentId!.Value, ct);

    /// <inheritdoc />
    public Task<Dictionary<int, int>> CountOpenByBookingStatusAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
        => CountOpenAsync(ids, x => x.BookingStatusId != null && ids.Contains(x.BookingStatusId.Value), x => x.BookingStatusId!.Value, ct);

    /// <inheritdoc />
    public Task<Dictionary<int, int>> CountOpenByPartnerAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
        => CountOpenAsync(ids, x => ids.Contains(x.PartnerId), x => x.PartnerId, ct);

    /// <inheritdoc />
    public Task<Dictionary<int, int>> CountOpenByPartnerGroupAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
        => CountOpenAsync(ids, x => ids.Contains(x.PartnerGroupId), x => x.PartnerGroupId, ct);

    /// <summary>
    /// Hàm làm gì: đếm đơn ĐANG MỞ (Booked / In-house — <c>Reservation.Status</c> máy chủ suy từ mọi phòng của đơn) theo một cột danh mục, MỘT câu GROUP BY trong khách sạn của request.
    /// Tham số: <paramref name="ids"/> — Id danh mục; <paramref name="match"/> — điều kiện cột; <paramref name="key"/> — cột gom; <paramref name="ct"/> — token huỷ. Tác dụng phụ: một lần đọc CSDL.
    /// </summary>
    private async Task<Dictionary<int, int>> CountOpenAsync(IReadOnlyCollection<int> ids, Expression<Func<Reservation, bool>> match, Expression<Func<Reservation, int>> key, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(ids);
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed)
        if (ids.Count == 0) return [];

        return await query.AsNoTracking()
            .Where(x => x.Status == EReservationRoomStatus.Booked || x.Status == EReservationRoomStatus.Checkin)
            .Where(match)
            .CountByKeyAsync(key, ct);
    }
}
