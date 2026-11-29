using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace App.Tests.PMS.Modules.TicketPriceEarlyLate;

/// <summary>
/// Ghi lại mức cô lập mà MÃ YÊU CẦU khi mở giao dịch. Không đọc từ giao dịch ADO của SQLite: SQLite nâng ReadCommitted thành Serializable nên đọc ở đó luôn thấy Serializable (bài thử mù).
/// </summary>
public sealed class TicketPriceEarlyLateIsolationRecorder : DbTransactionInterceptor
{
    /// <summary>Mức cô lập được yêu cầu ở lần mở giao dịch gần nhất.</summary>
    public IsolationLevel? Last { get; private set; }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<DbTransaction>> TransactionStartingAsync(DbConnection connection, TransactionStartingEventData eventData, InterceptionResult<DbTransaction> result, CancellationToken cancellationToken = default)
    {
        Last = eventData.IsolationLevel;
        return base.TransactionStartingAsync(connection, eventData, result, cancellationToken);
    }
}
