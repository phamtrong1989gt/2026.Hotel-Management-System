using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;
using System.Data;

namespace App.Modules.PMS.Application;

public partial class FolioService
{
    /// <summary>
    /// Khung CHUNG của mọi lệnh ghi tiền (TX-05 ghi · TX-07 huỷ; R-08-02-18…20, R-08-04-23 / 24): kiểm hình dạng <c>RequestId</c> → tra <c>CommandRequest</c> (đã Thành công / ERR-STATE thì trả kết quả cũ, không ghi lần hai) → kiểm đầu vào độc lập giao diện (TRƯỚC khoá)
    /// → mở giao dịch <c>ReadCommitted</c> và chạy <paramref name="body"/> (khoá <c>TimeSystem</c> chia sẻ → <c>Reservation</c> → <c>Shift</c> → giao dịch gốc nằm TRONG body). ERR-STATE lưu ở giao dịch RIÊNG (<c>RejectStateAsync</c>);
    /// ERR-BUSY, ERR-DAY, ERR-INPUT và mọi từ chối khác KHÔNG lưu (gửi lại sau khi sửa vẫn chạy được). Không có trạng thái ghi một phần: lỗi ở bất kỳ phần nào thì cả giao dịch hoàn lại.
    /// </summary>
    private async Task<APIResponse<TResult>> ExecuteAsync<TResult>(
        string? rawRequestId,
        Func<APIResponse<TResult>?> validate,
        Func<TimeSpan, Task<FolioAttempt<TResult>>> body,
        CancellationToken ct,
        Func<TResult, Task>? rebuild = null,
        Func<APIResponse<TResult>>? onUniqueViolation = null)
        where TResult : class, ICommandRequestResult, new()
    {
        var requestId = CommandRequestGuard.Normalize(rawRequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<TResult>(requestId);
            if (shape is not null)
                return shape;

            var replay = await _guard.ReplayAsync<TResult>(requestId, FolioRules.MsgStateFallback, rebuild, ct);
            if (replay is not null)
                return replay;

            var invalid = validate();
            if (invalid is not null)
                return invalid;

            var timeout = await LockTimeoutAsync(ct);
            var attempt = await _transaction.ExecuteInTransactionAsync(() => body(timeout), IsolationLevel.ReadCommitted, ct);
            // Hai request y hệt gửi cùng lúc: lần sau chờ khoá xong mới thấy lần trước đã ghi ⇒ tra lại RequestId, trả đúng kết quả lần đầu (R-08-02-20).
            if (attempt.Response is { Status: false } && await _guard.ReplayAsync<TResult>(requestId, FolioRules.MsgStateFallback, rebuild, ct) is { } committed)
                return committed;
            if (attempt.Response is not null)
                return attempt.Response;

            return await _guard.RejectStateAsync<TResult>(requestId, attempt.ReasonCode, attempt.StateMessage, ct, rebuild);
        }
        catch (FolioLockTimeoutException ex)
        {
            _logger.LogWarning(ex, "Folio: chờ khoá TX-05 / TX-07 quá hạn");
            return Reject<TResult>(FolioRules.CodeErrBusy, FolioRules.MsgErrBusy);
        }
        catch (FolioAbortException ex)
        {
            return Reject<TResult>(ex.Code, ex.Message);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            // R-08-02-2: bản ghi tham chiếu thuộc khách sạn khác (hoặc không tồn tại) ⇒ từ chối, không ghi gì, không tiết lộ.
            return Reject<TResult>(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            try
            {
                var replay = await _guard.ReplayAsync<TResult>(requestId, FolioRules.MsgStateFallback, rebuild, ct);
                if (replay is not null)
                    return replay;
                // ĐỢT 3 (R-08-06-18 lớp 3): người gọi đổi vi phạm chỉ mục duy nhất thành mã riêng KHÔNG lưu (vd. tiền phòng đã ghi ⇒ TRUNG) thay vì ERR-STATE.
                if (onUniqueViolation is not null)
                    return onUniqueViolation();
                // UX_Transaction_ReferentId_CreateCancel / UX_FolioPageInfo_… / UX_FolioSetting_HotelId: bên thua cuộc đua ⇒ ERR-STATE (lưới an toàn ở CSDL — R-08-04-16).
                return await _guard.RejectStateAsync<TResult>(requestId, FolioRules.ReasonStateChanged, FolioRules.MsgStateFallback, ct, rebuild);
            }
            catch (Exception inner) { return _logger.LogErrorAndReturn<TResult>(inner); }
        }
        catch (Exception ex)
        {
            // Lần gửi trùng thua cuộc đua (vd. lỗi cập nhật đồng thời): lần đầu đã lưu kết quả thì trả kết quả đó (R-08-02-20).
            try
            {
                if (await _guard.ReplayAsync<TResult>(requestId, FolioRules.MsgStateFallback, rebuild, ct) is { } committed)
                    return committed;
            }
            catch (Exception inner) { _logger.LogWarning(inner, "Folio: tra lại RequestId sau lỗi không được"); }

            // Nạn nhân bế tắc: CSDL đã hoàn tác hết ⇒ báo đang bận để bấm lại (A-238). KHÔNG tự chạy lại ở đây: khung này có lúc nằm trong giao dịch của module khác, mà giao dịch đó cũng đã bị huỷ.
            if (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
            {
                _logger.LogWarning(ex, "Folio: bị chọn làm nạn nhân bế tắc");
                return Reject<TResult>(FolioRules.CodeErrBusy, FolioRules.MsgErrBusy);
            }

            return _logger.LogErrorAndReturn<TResult>(ex);
        }
    }

    /// <summary>
    /// Mở đầu thân giao dịch ghi tiền theo ĐÚNG thứ tự khoá (R-08-02-20): (1) khoá CHIA SẺ <c>TimeSystem</c> và đọc ngày DƯỚI khoá (không có dòng ⇒ <c>NO_SYSTEM_DATE</c>); (2) so <c>ExpectedDate</c> (lệch ⇒ <c>ERR-DAY</c>, KHÔNG lưu);
    /// (3) khoá hàng đơn ĐỘC QUYỀN cho MỌI lệnh ghi tiền (A-238): lệnh nào cũng thêm dòng rồi đọc lại cả bill để trả số dư, nên hai lệnh cùng đơn chỉ khoá chia sẻ thì mỗi bên chờ dòng chưa commit của bên kia ⇒ bế tắc 1205; (3b) khoá CHIA SẺ mọi phòng-đơn của đơn (ĐỢT 3, A-136); (4) nạp đơn + phòng-đơn DƯỚI khoá. Trả (ngữ cảnh, ngày hệ thống) hoặc phản hồi dừng.
    /// </summary>
    private async Task<(FolioContext? Context, DateTime Date, APIResponse<TResult>? Stop)> BeginAsync<TResult>(int reservationId, DateTime? expectedDate, TimeSpan timeout, CancellationToken ct)
        where TResult : class, ICommandRequestResult, new()
    {
        var locked = await _rowLock.LockSystemDateAsync(timeout, ct);
        if (locked is not { } date)
            return (null, default, Reject<TResult>(FolioRules.CodeNoSystemDate, FolioRules.MsgNoSystemDate));
        if (expectedDate is not { } expected)
            return (null, default, Reject<TResult>(FolioRules.CodeErrInput, FolioRules.MsgErrInput));
        if (expected.Date != date.Date)
            return (null, default, Reject<TResult>(FolioRules.CodeErrDay, FolioRules.MsgErrDay(expected, date)));

        await _reservations.RequireSameHotelAsync(reservationId, ct);
        if (!await _rowLock.LockReservationAsync(reservationId, exclusive: true, timeout, ct))
            return (null, default, Reject<TResult>(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound));
        // ĐỢT 3 (A-136 mục 4, drift review #28 / A-134): khoá CHIA SẺ phòng-đơn của đơn TRƯỚC khi đọc trạng thái và TRƯỚC mọi INSERT — cùng thứ tự Reservation → ReservationRoom của K07 / K10, nên
        // hoàn tác Check-in / Check-out (độc quyền phòng-đơn) và lệnh ghi Folio không chen nhau; trạng thái phòng-đơn của ngữ cảnh đọc DƯỚI khoá này.
        await _rowLock.LockReservationRoomsSharedAsync(reservationId, timeout, ct);
        var context = await LoadContextAsync(reservationId, ct);
        return context is null
            ? (null, default, Reject<TResult>(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound))
            : (context, date.Date, null);
    }

    /// <summary>Hình dạng chung của lệnh ghi tiền (độc lập giao diện, TRƯỚC khoá): thiếu <c>ExpectedDate</c> ⇒ <c>ERR-INPUT</c> (R-08-02-19).</summary>
    private static APIResponse<TResult>? ValidateExpectedDate<TResult>(DateTime? expectedDate) where TResult : class, ICommandRequestResult, new()
        => expectedDate is null || expectedDate.Value == default
            ? Reject<TResult>(FolioRules.CodeErrInput, FolioRules.MsgErrInput)
            : null;
}
