using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace App.Tests.PMS.Modules.NotificationRule;

/// <summary>
/// Bộ chặn lệnh SQL của test quy tắc thông báo: ghi từng câu lệnh kèm mức cô lập mà dịch vụ đã xin cho giao dịch đang chạy (SQLite luôn báo Serializable nên đọc từ <see cref="NotificationRuleTransactionProbe"/>), và cho phép «người khác» chen một việc ngay trước một câu lệnh.
/// </summary>
public sealed class NotificationRuleCommandSpy : DbCommandInterceptor
{
    /// <summary>Câu lệnh đã chạy: (SQL, mức cô lập của giao dịch dịch vụ đang chạy — null = ngoài giao dịch).</summary>
    public List<(string Sql, IsolationLevel? Isolation)> Commands { get; } = [];

    /// <summary>Giao dịch đang chạy của yêu cầu gần nhất.</summary>
    public NotificationRuleTransactionProbe? Transaction { get; set; }

    /// <summary>Việc chạy trước mỗi câu lệnh (nhận SQL) — mô phỏng người khác ghi chen.</summary>
    public Action<string>? Before { get; set; }

    /// <summary>Hàm làm gì: các lần ĐỌC bảng <paramref name="table"/> kèm mức cô lập. Trả về: danh sách mức cô lập theo thứ tự. Tác dụng phụ: không.</summary>
    /// <param name="table">Tên bảng.</param>
    /// <returns>Mức cô lập của từng lần đọc.</returns>
    public List<IsolationLevel?> ReadsOf(string table)
        => Commands.Where(c => c.Sql.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase) && c.Sql.Contains($"\"{table}\"", StringComparison.Ordinal)).Select(c => c.Isolation).ToList();

    /// <inheritdoc />
    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Record(command);
        return result;
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        Record(command);
        return ValueTask.FromResult(result);
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<object> result, CancellationToken cancellationToken = default)
    {
        Record(command);
        return ValueTask.FromResult(result);
    }

    private void Record(DbCommand command)
    {
        Before?.Invoke(command.CommandText);
        Commands.Add((command.CommandText, Transaction?.Current));
    }
}
