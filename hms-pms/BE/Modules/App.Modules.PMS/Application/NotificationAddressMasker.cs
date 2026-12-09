using System.Globalization;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Application;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="INotificationAddressMasker"/> (K76, EV-30). Đọc theo lô rồi lưu (KHÔNG UpdateWhereAsync / ExecuteUpdate — conventions); chỉ đặt <c>***</c> ở dòng có địa chỉ (CK_NotificationLog_RecipientAddress cấm địa chỉ ở dòng Skipped);
/// nhật ký «RecipientAddress: đã đổi» / «ErrorMessage: đã đổi» KHÔNG kèm giá trị (R-14-04-49, Q-62). Dòng đã che bỏ qua — chạy lặp an toàn.
/// <para>EV-24 / EV-30 (vòng sửa 2, điều phối): chạy TRONG scope / giao dịch của nơi phát như ba bên nhận EV-24 khác của PMS (Complaint, Reservation, StayDeclaration) — KHÔNG mở giao dịch riêng; lỗi ⇒ nạp lại dòng đã đổi rồi NÉM
/// (ẩn danh hoá / gộp thất bại — fail-closed về dữ liệu cá nhân). Hết hạn lưu CF-26: giao dịch riêng (bộ lập lịch, scope riêng).</para>
/// </summary>
public sealed class NotificationAddressMasker : INotificationAddressMasker
{
    private const int ChunkSize = 500;
    private readonly INotificationLogRepository _logs;
    private readonly ILogService _logService;
    private readonly ITransactionExecutor _transaction;

    /// <summary>Hàm làm gì: khởi tạo. Tham số: repository nhật ký gửi, nhật ký lõi, bộ chạy giao dịch. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logs">Repository nhật ký gửi.</param>
    /// <param name="logService">Nhật ký lõi.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    public NotificationAddressMasker(INotificationLogRepository logs, ILogService logService, ITransactionExecutor transaction)
    {
        _logs = logs;
        _logService = logService;
        _transaction = transaction;
    }

    /// <inheritdoc />
    public async Task<int> MaskCustomerAsync(int customerId, CancellationToken ct = default)
    {
        var total = 0;
        while (true)
        {
            var rows = await _logs.SearchTopAsync(ChunkSize, x => x.CustomerId == customerId && !x.IsAddressMasked, q => q.OrderBy(x => x.Id), cancellationToken: ct);   // theo lô tại CSDL
            if (rows.Count == 0)
                return total;
            await SaveOrRevertAsync(rows, MaskLines(rows), ct);
            total += rows.Count;
            if (rows.Count < ChunkSize)
                return total;
        }
    }

    /// <inheritdoc />
    public async Task<int> ReassignCustomerAsync(int mergedCustomerId, int keepCustomerId, CancellationToken ct = default)
    {
        if (mergedCustomerId == keepCustomerId)
            return 0;
        var total = 0;
        while (true)
        {
            var rows = await _logs.SearchTopAsync(ChunkSize, x => x.CustomerId == mergedCustomerId, q => q.OrderBy(x => x.Id), cancellationToken: ct);
            if (rows.Count == 0)
                return total;
            var lines = new List<LogLine>(rows.Count);
            foreach (var row in rows)
            {
                var id = row.Id.ToString(CultureInfo.InvariantCulture);
                lines.Add(new LogLine(nameof(NotificationLog), id,
                    string.Format(CultureInfo.InvariantCulture, "CustomerId: {0} → {1}", mergedCustomerId, keepCustomerId)));   // mã khách, không phải dữ liệu cá nhân (R-14-04-49)
                row.CustomerId = keepCustomerId;
                _logs.Update(row);
            }

            await SaveOrRevertAsync(rows, lines, ct);
            total += rows.Count;
            if (rows.Count < ChunkSize)
                return total;
        }
    }

    /// <inheritdoc />
    public async Task<int> MaskExpiredAsync(int retentionDays, DateTime now, CancellationToken ct = default)
    {
        var limit = now.AddDays(-Math.Max(1, retentionDays));
        var rows = await _logs.SearchTopAsync(NotificationLogRules.MaskBatchSize, x => !x.IsAddressMasked && x.RecipientAddress != null && x.CreatedDate < limit, q => q.OrderBy(x => x.CreatedDate).ThenBy(x => x.Id), cancellationToken: ct);
        foreach (var chunk in rows.Chunk(ChunkSize))
        {
            var part = chunk.ToList();
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var lines = MaskLines(part);
                if (lines.Count > 0)
                    await _logService.AddLogsAsync(lines);   // nhật ký TRƯỚC khi lưu
                await _logs.SaveChangesAsync(ct);
            }, cancellationToken: ct);
        }

        return rows.Count;
    }

    /// <summary>[Rule] R-14-04-45, 49: ghi đè hai cột + cờ trên các dòng (đánh dấu Update), trả MỘT dòng nhật ký mỗi cột đã ghi đè. Tham số: các dòng. Trả về: dòng nhật ký. Tác dụng phụ: đổi thực thể (chưa lưu).</summary>
    /// <param name="rows">Dòng nhật ký gửi.</param>
    /// <returns>Dòng nhật ký lõi.</returns>
    private List<LogLine> MaskLines(List<NotificationLog> rows)
    {
        var lines = new List<LogLine>();
        foreach (var row in rows)
        {
            var id = row.Id.ToString(CultureInfo.InvariantCulture);
            if (row.RecipientAddress is not null)
            {
                row.RecipientAddress = NotificationLogRules.MaskedAddress;
                lines.Add(new LogLine(nameof(NotificationLog), id, "RecipientAddress: đã đổi"));
            }

            if (!string.IsNullOrEmpty(row.ErrorMessage))
            {
                row.ErrorMessage = NotificationLogRules.PersonalDataRemoved;
                lines.Add(new LogLine(nameof(NotificationLog), id, "ErrorMessage: đã đổi"));
            }

            row.IsAddressMasked = true;
            _logs.Update(row);
        }

        return lines;
    }

    /// <summary>Hàm làm gì: ghi nhật ký rồi lưu TRONG giao dịch của nơi gọi; lỗi ⇒ nạp lại các dòng đã đổi (không để lần lưu sau của cùng yêu cầu ghi nhầm) rồi NÉM. Tác dụng phụ: adm.Log + UPDATE.</summary>
    /// <param name="rows">Dòng đã đổi.</param>
    /// <param name="lines">Dòng nhật ký.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tác vụ.</returns>
    private async Task SaveOrRevertAsync(List<NotificationLog> rows, List<LogLine> lines, CancellationToken ct)
    {
        try
        {
            if (lines.Count > 0)
                await _logService.AddLogsAsync(lines);   // nhật ký TRƯỚC khi lưu
            await _logs.SaveChangesAsync(ct);
        }
        catch
        {
            foreach (var row in rows)
                await _logs.ReloadEntityAsync(row, CancellationToken.None);
            throw;
        }
    }
}
