using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using DayPriceEntity = App.Modules.PMS.Domain.TicketPriceForDay;

namespace App.Tests.PMS.Modules.TicketPriceForDay;

/// <summary>
/// Mô phỏng NGƯỜI KHÁC ghi chen giữa lúc dịch vụ nạp ô và lúc lưu: ngay trước lần lưu ĐẦU TIÊN có thay đổi ô giá, chạy một câu SQL trên cùng kết nối / giao dịch.
/// </summary>
public sealed class ConcurrentWriteInterceptor : SaveChangesInterceptor
{
    private readonly string _sql;

    public ConcurrentWriteInterceptor(string sql) => _sql = sql;

    public int Fired { get; private set; }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (Fired == 0 && eventData.Context!.ChangeTracker.Entries<DayPriceEntity>().Any(x => x.State != EntityState.Unchanged))
        {
            Fired++;
            await eventData.Context.Database.ExecuteSqlRawAsync(_sql, cancellationToken);
        }

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
