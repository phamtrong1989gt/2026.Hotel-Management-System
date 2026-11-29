using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace App.Tests.PMS.Modules.TicketPriceForHour;

/// <summary>
/// Dựng tình huống ĐUA: ngay trước lần lưu đầu tiên thoả <see cref="When"/>, chạy câu SQL <see cref="Competitor"/> (người khác ghi trước) trên cùng kết nối.
/// </summary>
public sealed class TicketPriceForHourRaceInterceptor : SaveChangesInterceptor
{
    /// <summary>Điều kiện nhận ra lần lưu cần chen.</summary>
    public required Func<ChangeTracker, bool> When { get; init; }

    /// <summary>Câu SQL của bên cạnh tranh.</summary>
    public required string Competitor { get; init; }

    /// <summary>Đã chen hay chưa.</summary>
    public bool Fired { get; private set; }

    /// <inheritdoc />
    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (!Fired && When(eventData.Context!.ChangeTracker))
        {
            Fired = true;
            await eventData.Context.Database.ExecuteSqlRawAsync(Competitor, cancellationToken);
        }

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
