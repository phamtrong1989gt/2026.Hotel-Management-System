using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace App.Tests.PMS.Modules.TicketPriceEarlyLate;

/// <summary>
/// Đóng vai «người thứ hai bật cùng lúc» (R-04-03-12): đúng lần lưu đầu tiên bật một tiêu đề phụ phí, ghi chen câu SQL <see cref="Competitor"/> trên cùng kết nối — sau khi dịch vụ đã đọc danh sách tiêu đề đang bật, trước khi lệnh bật chạm CSDL.
/// </summary>
public sealed class TicketPriceEarlyLateActivationInterceptor : SaveChangesInterceptor
{
    private bool _fired;

    /// <summary>Câu SQL của người thắng.</summary>
    public required string Competitor { get; init; }

    /// <summary>Đã chen chưa.</summary>
    public bool Fired => _fired;

    /// <inheritdoc />
    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (!_fired && eventData.Context!.ChangeTracker.Entries<TicketPriceEALCheckIn>().Any(e => e.State == EntityState.Modified && e.Entity.IsActive))
        {
            _fired = true;
            await eventData.Context.Database.ExecuteSqlRawAsync(Competitor, cancellationToken);
        }

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
