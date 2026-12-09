using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace App.Tests.PMS.Modules.AdvancedNote;

/// <summary>
/// Bộ chặn EF ghi lại MỖI lần đọc bảng tham chiếu (vd <c>RoomAdvancedNote</c>, <c>Complaint</c>, <c>Reservation</c>): câu đọc có nằm trong giao dịch không và mức cô lập mà MÃ YÊU CẦU khi mở giao dịch đó (A-140 C3, lessons #26).
/// Dùng chung cho ba danh mục của đợt sửa nhóm 2 (AdvancedNote · ComplaintCategory · PaymentMethod). Không đọc mức cô lập từ giao dịch ADO của SQLite: SQLite nâng ReadCommitted thành Serializable nên đọc ở đó luôn thấy Serializable (bài thử mù — khuôn <c>TicketPriceForHourIsolationRecorder</c>).
/// </summary>
/// <param name="table">Tên bảng tham chiếu cần canh (khớp <c>FROM "&lt;bảng&gt;" </c> trong câu SQL EF sinh).</param>
public sealed class CatalogReferenceCountRecorder(string table) : DbTransactionInterceptor, IDbCommandInterceptor
{
    private readonly string _marker = $"FROM \"{table}\" ";
    private IsolationLevel? _requested;

    /// <summary>Mỗi lần đọc bảng tham chiếu: (mức cô lập đã yêu cầu khi mở giao dịch — null khi đọc NGOÀI giao dịch, có đang trong giao dịch không).</summary>
    public List<(IsolationLevel? Isolation, bool InTransaction)> Reads { get; } = [];

    /// <inheritdoc />
    public override InterceptionResult<DbTransaction> TransactionStarting(DbConnection connection, TransactionStartingEventData eventData, InterceptionResult<DbTransaction> result)
    {
        _requested = eventData.IsolationLevel;
        return base.TransactionStarting(connection, eventData, result);
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<DbTransaction>> TransactionStartingAsync(DbConnection connection, TransactionStartingEventData eventData, InterceptionResult<DbTransaction> result, CancellationToken cancellationToken = default)
    {
        _requested = eventData.IsolationLevel;
        return base.TransactionStartingAsync(connection, eventData, result, cancellationToken);
    }

    /// <inheritdoc />
    public InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Record(command);
        return result;
    }

    /// <inheritdoc />
    public ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        Record(command);
        return ValueTask.FromResult(result);
    }

    /// <summary>Hàm làm gì: ghi một lần đọc nếu câu SQL đọc bảng đang canh. Tham số: <paramref name="command"/> — lệnh ADO sắp chạy. Tác dụng phụ: thêm một mục vào <see cref="Reads"/>.</summary>
    /// <param name="command">Lệnh ADO.</param>
    private void Record(DbCommand command)
    {
        if (!command.CommandText.Contains(_marker, StringComparison.Ordinal)) return;
        var inTransaction = command.Transaction is not null;
        Reads.Add((inTransaction ? _requested : null, inTransaction));
    }
}
