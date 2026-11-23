using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IPaymentRepository"/> trên database Operational (<see cref="RoutedEntityRepository{T, TRepo}"/> — gắn vai trò + route qua <c>AddRoutedRepository</c>).
/// Phụ thuộc: <see cref="DbContext"/> của vai trò Operational (<c>OperationalContext</c>), <see cref="IMemoryCache"/>.
/// </summary>
public class PaymentRepository : RoutedEntityRepository<Payment, IPaymentRepository>, IPaymentRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    public PaymentRepository(DbContext context, IMemoryCache cache) : base(context, cache)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Dùng <c>CountByKeyAsync</c> của lõi (một câu GROUP BY, không nạp dòng vào bộ nhớ); cột <c>Status</c> là bit NOT NULL nên khoá không NULL.</remarks>
    public Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<Payment, bool>> predicate, CancellationToken ct = default)
        => _context.Set<Payment>().Where(predicate).CountByKeyAsync(x => x.Status, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY (<c>CountByKeyAsync</c> của lõi) trên <c>Reservation.PaymentId</c> có chỉ mục <c>IX_Reservation_PaymentId</c>; hàng NULL bị loại trước khi gom nhóm nên khoá không NULL. Chỉ ĐỌC.</remarks>
    public Task<Dictionary<int, int>> CountReservationsByPaymentAsync(IReadOnlyCollection<int> paymentIds, CancellationToken ct = default)
    {
        var ids = paymentIds.ToList();
        return _context.Set<Reservation>()
            .Where(x => x.PaymentId != null && ids.Contains(x.PaymentId.Value))
            .CountByKeyAsync(x => x.PaymentId!.Value, ct);
    }
}
