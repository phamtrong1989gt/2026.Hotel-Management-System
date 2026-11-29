using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace App.Tests.PMS.Modules.TicketPriceForHour;

/// <summary>Ghi lại mọi câu SQL đọc của một request (khoá việc chỉ đọc đúng cột được phép, R-04-02-3).</summary>
public sealed class TicketPriceForHourCommandRecorder : DbCommandInterceptor
{
    /// <summary>Câu SQL đã chạy.</summary>
    public List<string> Commands { get; } = [];

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        Commands.Add(command.CommandText);
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }
}
