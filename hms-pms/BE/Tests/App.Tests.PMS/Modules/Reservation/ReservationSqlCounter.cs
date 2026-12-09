using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Đếm lệnh SQL đọc (reader / scalar) mà EF gửi — test «không N+1» của hộp chi tiết đơn 2026-12-03 (lưới giá B1, tiền B3, lịch sử B5): số lệnh KHÔNG được tăng theo số phòng-đơn.
/// </summary>
public sealed class ReservationSqlCounter : DbCommandInterceptor
{
    /// <summary>Câu SQL đã gửi (theo thứ tự).</summary>
    public List<string> Commands { get; } = [];

    /// <summary>Bật / tắt ghi (tắt khi gieo dữ liệu).</summary>
    public bool Enabled { get; set; }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        Record(command);
        return ValueTask.FromResult(result);
    }

    /// <inheritdoc />
    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Record(command);
        return result;
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<object> result, CancellationToken cancellationToken = default)
    {
        Record(command);
        return ValueTask.FromResult(result);
    }

    private void Record(DbCommand command)
    {
        if (Enabled)
            Commands.Add(command.CommandText);
    }
}
