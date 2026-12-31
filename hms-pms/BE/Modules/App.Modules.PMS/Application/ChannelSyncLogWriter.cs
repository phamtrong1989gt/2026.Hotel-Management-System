using App.Modules.PMS.Application.HotelLink;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>Bản cài <see cref="IChannelSyncLogWriter"/>. Gọi NGOÀI giao dịch nghiệp vụ.</summary>
public sealed class ChannelSyncLogWriter : IChannelSyncLogWriter
{
    private readonly IChannelSyncLogRepository _logs;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<ChannelSyncLogWriter> _logger;

    public ChannelSyncLogWriter(IChannelSyncLogRepository logs, ICurrentUserService currentUser, ILogger<ChannelSyncLogWriter> logger)
    {
        _logs = logs;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task WriteAsync(ChannelSyncLogEntry entry, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ChannelSyncLog? row = null;
        try
        {
            row = new ChannelSyncLog
            {
                Operation = entry.Operation,
                Result = entry.Result,
                Scope = Cut(entry.Scope, ChannelSyncLog.ScopeMaxLength) ?? string.Empty,
                ItemCount = Math.Max(0, entry.ItemCount),
                ErrorCode = Cut(entry.ErrorCode, ChannelSyncLog.ErrorCodeMaxLength),
                Message = Cut(HotelLinkRedactor.Redact(entry.Message), ChannelSyncLog.MessageMaxLength),
                RequestPayload = CutPayload(HotelLinkRedactor.Redact(entry.RequestPayload)),
                ResponsePayload = CutPayload(HotelLinkRedactor.Redact(entry.ResponsePayload)),
                DurationMs = Math.Max(0, entry.DurationMs),
                CreatedDate = AppClock.Now,   // [giờ-thật] mốc nhật ký
                CreatedUser = entry.Automatic ? 0 : _currentUser.UserId,
            };
            // Việc tự động lỗi lặp giống hệt, không gửi được gì: tối đa một dòng mỗi giờ (R-16-08-2).
            if (entry.Automatic && row.Result == EChannelSyncResult.Failed && row.ItemCount == 0 && await RepeatedAsync(row, ct))
                return;
            await _logs.AddAsync(row, ct);
            await _logs.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (row is not null)
                _logs.Forget(row);
            _logger.LogError(ex, "Không ghi được nhật ký Hotel Link của lượt {Operation}", entry.Operation);
        }
    }

    public const string CutMark = "(đã cắt)";

    private Task<bool> RepeatedAsync(ChannelSyncLog row, CancellationToken ct)
    {
        var (operation, errorCode, message, since) = (row.Operation, row.ErrorCode, row.Message, row.CreatedDate.AddHours(-1));
        return _logs.AnyAsync(x => x.Operation == operation && x.CreatedUser == 0 && x.Result == EChannelSyncResult.Failed
            && x.ErrorCode == errorCode && x.Message == message && x.CreatedDate >= since, ct);
    }

    private static string? CutPayload(string? text)
        => text is null || text.Length <= ChannelSyncLog.PayloadMaxLength ? text : text[..(ChannelSyncLog.PayloadMaxLength - CutMark.Length)] + CutMark;

    private static string? Cut(string? text, int max) => text is null || text.Length <= max ? text : text[..max];
}
