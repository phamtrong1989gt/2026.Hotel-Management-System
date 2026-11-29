using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace App.Tests.PMS.Modules.TicketPriceForDay;

/// <summary>Ghi lại MỌI câu đọc chạm một bảng cho trước và câu đó có chạy TRONG giao dịch hay không.</summary>
public sealed class TransactionProbeInterceptor : DbCommandInterceptor
{
    private static readonly string[] Tables = ["RoomType", "PartnerGroup"];

    /// <summary>(bảng, có giao dịch) theo thứ tự chạy.</summary>
    public List<(string Table, bool InTransaction)> Reads { get; } = [];

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        foreach (var table in Tables)
        {
            if (command.CommandText.Contains($"FROM \"{table}\"", StringComparison.Ordinal))
                Reads.Add((table, command.Transaction is not null));
        }

        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }
}
