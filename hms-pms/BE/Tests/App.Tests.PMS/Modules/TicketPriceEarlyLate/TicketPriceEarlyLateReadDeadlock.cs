using System.Data.Common;
using App.Tests.PMS.Modules.Complaint;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace App.Tests.PMS.Modules.TicketPriceEarlyLate;

/// <summary>Bế tắc 1205 ngay ở CÂU ĐỌC đầu tiên trong giao dịch chạm bảng phụ phí — trước khi lượt đó kịp thấy bảng nào đang áp dụng. Ném một lần.</summary>
public sealed class TicketPriceEarlyLateReadDeadlock : DbCommandInterceptor
{
    /// <summary>Đã ném chưa.</summary>
    public bool Fired { get; private set; }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        if (!Fired && command.Transaction is not null && command.CommandText.Contains("\"TicketPriceEALCheckIn\"", StringComparison.Ordinal))
        {
            Fired = true;
            throw new FakeDeadlockException();
        }

        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }
}
