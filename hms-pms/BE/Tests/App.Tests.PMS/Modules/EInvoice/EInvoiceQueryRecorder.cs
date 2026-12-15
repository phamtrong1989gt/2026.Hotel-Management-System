using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace App.Tests.PMS.Modules.EInvoice;

/// <summary>
/// Ghi mỗi câu đọc CSDL (dạng <c>READ: &lt;câu SQL&gt;</c>) vào danh sách chung của <see cref="EInvoiceServiceRig.Events"/>, cùng danh sách với sự kiện xin khoá hàng — để test chứng minh
/// thứ tự «khoá rồi mới đọc». Chỉ ghi, không đổi hành vi của câu lệnh.
/// </summary>
public sealed class EInvoiceQueryRecorder : DbCommandInterceptor
{
    private readonly List<string> _events;

    /// <summary>Tạo bộ ghi vào danh sách sự kiện của giàn test.</summary>
    /// <param name="events">Danh sách chung (khoá khi ghi).</param>
    public EInvoiceQueryRecorder(List<string> events) => _events = events;

    /// <inheritdoc />
    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Record(command);
        return base.ReaderExecuting(command, eventData, result);
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        Record(command);
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }

    private void Record(DbCommand command)
    {
        lock (_events)
            _events.Add("READ: " + command.CommandText);
    }
}
