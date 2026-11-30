using System.Data;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Persistence.Base;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

public partial class ShiftService
{
    /// <summary>
    /// Khung CHUNG của mọi lệnh ghi TX-14 (R-10-01-18…21, R-10-02-32…34): kiểm hình dạng <c>RequestId</c> → tra <c>CommandRequest</c> (đã Thành công / ERR-STATE thì trả kết quả cũ, không ghi lần hai) → kiểm đầu vào độc lập giao diện (TRƯỚC khoá)
    /// → mở giao dịch <c>ReadCommitted</c> và chạy <paramref name="body"/> (khoá chia sẻ <c>TimeSystem</c> rồi khoá độc quyền <c>Shift</c> nằm TRONG body). ERR-STATE lưu ở giao dịch RIÊNG (<c>RejectStateAsync</c>), NGOẠI LỆ <c>EXPECTED_CASH_DOI</c> lưu CÙNG giao dịch chính (lệnh không ghi gì khác — <c>StateExpectedChangedAsync</c>); ERR-BUSY và mọi từ chối khác KHÔNG lưu.
    /// </summary>
    private async Task<APIResponse<TResult>> ExecuteAsync<TResult>(
        string? rawRequestId,
        Func<APIResponse<TResult>?> validate,
        Func<string, TimeSpan, Task<ShiftAttempt<TResult>>> body,
        CancellationToken ct,
        Func<Task<(string Reason, string Message)?>>? onUniqueViolation = null,
        Func<TResult, Task>? rebuild = null)
        where TResult : class, ICommandRequestResult, new()
    {
        var requestId = CommandRequestGuard.Normalize(rawRequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<TResult>(requestId);
            if (shape is not null)
                return shape;

            var replay = await _guard.ReplayAsync<TResult>(requestId, ShiftRules.MsgStateFallback, rebuild, ct);
            if (replay is not null)
                return replay;

            var invalid = validate();
            if (invalid is not null)
                return invalid;

            var timeout = await LockTimeoutAsync(ct);
            var attempt = await _transaction.ExecuteInTransactionAsync(() => body(requestId, timeout), IsolationLevel.ReadCommitted, ct);
            if (attempt.Response is not null)
                return attempt.Response;

            return await _guard.RejectStateAsync<TResult>(requestId, attempt.ReasonCode, attempt.StateMessage, ct);
        }
        catch (ShiftLockTimeoutException ex)
        {
            _logger.LogWarning(ex, "Ca làm việc: chờ khoá TX-14 quá hạn");
            return Reject<TResult>(ShiftRules.CodeErrBusy, ShiftRules.MsgErrBusy);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            try
            {
                var replay = await _guard.ReplayAsync<TResult>(requestId, ShiftRules.MsgStateFallback, rebuild, ct);
                if (replay is not null)
                    return replay;
                if (onUniqueViolation is not null && await onUniqueViolation() is { } state)
                    return await _guard.RejectStateAsync<TResult>(requestId, state.Reason, state.Message, ct);
                return _logger.LogErrorAndReturn<TResult>(ex);
            }
            catch (Exception inner) { return _logger.LogErrorAndReturn<TResult>(inner); }
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<TResult>(ex); }
    }

    /// <summary>Khoá độc quyền hàng ca rồi NẠP LẠI bản ghi có theo dõi (thấy bản đã commit mới nhất) — trả null khi ca không còn ở khách sạn này.</summary>
    private async Task<Shift?> LockAndLoadAsync(int shiftId, TimeSpan timeout, CancellationToken ct)
    {
        if (!await _rowLock.LockShiftAsync(shiftId, timeout, ct))
            return null;
        return await _shifts.FirstOrDefaultAsync(x => x.Id == shiftId, asNoTracking: false, cancellationToken: ct);
    }

    /// <summary>Ca chưa đóng của người đang đăng nhập (không theo dõi) — dùng để biết Id TRƯỚC khi khoá.</summary>
    private async Task<Shift?> FindMyUnclosedAsync(CancellationToken ct)
    {
        var me = _currentUser.UserId;
        return await _shifts.FirstOrDefaultAsync(x => x.UserId == me && x.Status != EShiftStatus.Closed, cancellationToken: ct);
    }

    private async Task WriteLogAsync(Shift shift, string action, IEnumerable<string> fieldLines)
    {
        var id = shift.Id.ToString();
        var lines = new List<LogLine> { new("Shift", id, action) };
        lines.AddRange(fieldLines.Select(x => new LogLine("Shift", id, x)));
        await _logService.AddLogsAsync(lines);
    }
}
