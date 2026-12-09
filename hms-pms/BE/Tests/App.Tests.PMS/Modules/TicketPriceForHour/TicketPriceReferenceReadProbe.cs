using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace App.Tests.PMS.Modules.TicketPriceForHour;

/// <summary>
/// Ghi mỗi câu SELECT kèm cờ «đang trong giao dịch» (<c>command.Transaction != null</c>) — để kiểm lệnh Thêm tiêu đề giá giờ / phụ phí đọc lại Loại phòng / Nhóm nguồn khách
/// TRONG giao dịch ghi (A-145), không phải trước đó. Dùng chung cho giàn TicketPriceForHour và TicketPriceEarlyLate.
/// </summary>
public sealed class TicketPriceReferenceReadProbe : DbCommandInterceptor
{
    /// <summary>Các lần đọc: câu lệnh + có giao dịch hay không.</summary>
    public List<(string Sql, bool InTransaction)> Reads { get; } = [];

    /// <summary>Lần đọc chạm bảng <paramref name="table"/> (so tên bảng trong ngoặc kép của SQLite); có <paramref name="beforeInsertInto"/> ⇒ chỉ các lần đọc TRƯỚC câu INSERT vào bảng đó (EF SQLite chèn bằng INSERT … RETURNING qua reader).</summary>
    /// <param name="table">Tên bảng.</param>
    /// <param name="beforeInsertInto">Bảng của câu INSERT làm mốc cắt (null = mọi lần đọc).</param>
    /// <returns>Các lần đọc khớp.</returns>
    public List<(string Sql, bool InTransaction)> Touching(string table, string? beforeInsertInto = null) => ReadsBefore(beforeInsertInto).Where(x => x.Sql.Contains($"FROM \"{table}\"", StringComparison.Ordinal)).ToList();

    private IEnumerable<(string Sql, bool InTransaction)> ReadsBefore(string? insertTable)
    {
        if (insertTable is null) return Reads;
        var insert = Reads.FindIndex(x => x.Sql.Contains($"INSERT INTO \"{insertTable}\"", StringComparison.Ordinal));
        return insert < 0 ? Reads : Reads.Take(insert);
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        Reads.Add((command.CommandText, command.Transaction != null));
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Reads.Add((command.CommandText, command.Transaction != null));
        return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<object> result, CancellationToken cancellationToken = default)
    {
        Reads.Add((command.CommandText, command.Transaction != null));
        return base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
    }
}
