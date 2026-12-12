using System.Globalization;
using System.Linq.Expressions;
using App.Modules.PMS.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Modules.AuditLog.Domain;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IReservationLogRepository"/> trên CSDL Operational (đăng ký <c>AddRoutedRepository</c>): đọc <c>adm.Log</c> của MỘT đơn, không theo dõi, không ghi.
/// Lọc tiền tố / phòng-đơn và con trỏ ở SQL (<c>LIKE 'x%'</c> / <c>LIKE '%y%'</c>), sắp <c>CreatedDate</c> giảm dần rồi <c>Id</c> giảm dần, cắt <c>take</c> dòng.
/// </summary>
public class ReservationLogRepository : RoutedEntityRepository<Log, IReservationLogRepository>, IReservationLogRepository
{
    /// <summary>Tên đối tượng nhật ký của đơn (A-67: mọi thao tác MOD-06 ghi dưới đơn cha).</summary>
    private const string ObjectName = "Reservation";

    /// <summary>Hàm làm gì: khởi tạo repository trên context Operational. Tham số: context của vai trò, bộ nhớ đệm. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    public ReservationLogRepository(DbContext context, IMemoryCache cache) : base(context, cache)
    {
    }

    /// <inheritdoc />
    public async Task<List<Log>> ListForReservationAsync(int reservationId, IReadOnlyCollection<string>? includePrefixes, IReadOnlyCollection<string> excludePrefixes, IReadOnlyCollection<string>? roomTokens,
        (DateTime At, int Id)? before, bool sameAtAllowed, int take, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(excludePrefixes);
        if (take <= 0 || includePrefixes is { Count: 0 } || roomTokens is { Count: 0 })
            return [];
        var objectId = reservationId.ToString(CultureInfo.InvariantCulture);
        var query = _context.Set<Log>().AsNoTracking().Where(x => x.Object == ObjectName && x.ObjectId == objectId);
        if (includePrefixes is not null)
            query = query.Where(AnyOf(includePrefixes, static (action, prefix) => Expression.Call(action, nameof(string.StartsWith), null, Expression.Constant(prefix))));
        foreach (var prefix in excludePrefixes)
            query = query.Where(x => !x.Action.StartsWith(prefix));
        if (roomTokens is not null)
            query = query.Where(AnyOf(roomTokens, static (action, token) => Expression.Call(action, nameof(string.Contains), null, Expression.Constant(token))));
        if (before is { } cursor)
        {
            var at = cursor.At;
            var id = cursor.Id;
            query = sameAtAllowed ? query.Where(x => x.CreatedDate <= at) : query.Where(x => x.CreatedDate < at || (x.CreatedDate == at && x.Id < id));
        }

        return await query.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id).Take(take).ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<List<Log>> ListMoneyLinesAsync(int reservationId, IReadOnlyCollection<int> transactionIds, int take, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(transactionIds);
        if (take <= 0 || transactionIds.Count == 0)
            return [];
        var folioId = reservationId.ToString(CultureInfo.InvariantCulture);
        var ids = transactionIds.Select(x => x.ToString(CultureInfo.InvariantCulture)).ToList();
        return await _context.Set<Log>().AsNoTracking()
            .Where(x => (x.Object == ReservationMoneyHistory.TransactionObject && ids.Contains(x.ObjectId))
                || (x.Object == ReservationMoneyHistory.FolioObject && x.ObjectId == folioId && x.Action == ReservationMoneyHistory.MoveAction))
            .OrderByDescending(x => x.Id).Take(take).ToListAsync(ct);
    }

    /// <summary>OR của một điều kiện chuỗi trên <c>Log.Action</c> cho từng giá trị (dịch được sang SQL: <c>Action LIKE … OR …</c>).</summary>
    private static Expression<Func<Log, bool>> AnyOf(IEnumerable<string> values, Func<Expression, string, Expression> test)
    {
        var parameter = Expression.Parameter(typeof(Log), "x");
        var action = Expression.Property(parameter, nameof(Log.Action));
        Expression? body = null;
        foreach (var value in values)
        {
            var one = test(action, value);
            body = body is null ? one : Expression.OrElse(body, one);
        }

        return Expression.Lambda<Func<Log, bool>>(body ?? Expression.Constant(false), parameter);
    }
}
