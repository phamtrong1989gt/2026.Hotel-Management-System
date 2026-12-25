using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace App.Tests.PMS.Modules.TicketPriceEarlyLate;

/// <summary>Người khác ghi xong GIỮA hai lượt chạy: ngay trước khi lượt thứ hai mở giao dịch, chạy câu SQL <see cref="Competitor"/> của họ (tự commit) trên cùng kết nối.</summary>
public sealed class TicketPriceEarlyLateRetryCompetitor : DbTransactionInterceptor
{
    private int _started;

    /// <summary>Câu SQL của người kia.</summary>
    public required string Competitor { get; init; }

    /// <summary>Đã chen hay chưa.</summary>
    public bool Fired { get; private set; }

    /// <inheritdoc />
    public override async ValueTask<InterceptionResult<DbTransaction>> TransactionStartingAsync(DbConnection connection, TransactionStartingEventData eventData, InterceptionResult<DbTransaction> result, CancellationToken cancellationToken = default)
    {
        if (++_started == 2)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = Competitor;
            await command.ExecuteNonQueryAsync(cancellationToken);
            Fired = true;
        }

        return result;
    }
}
