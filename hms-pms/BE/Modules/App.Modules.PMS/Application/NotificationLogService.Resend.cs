using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần GỬI LẠI (K74 <c>ResendNotification</c>; F-14-04 R-14-04-35…42) của <see cref="NotificationLogService"/>. Thứ tự: RequestId → dòng nguồn → điều kiện nút → ô nhập → khoá phiên theo dòng nguồn (chờ 0 — R-14-04-40)
/// → kiểm lại như lần đầu (không đủ ⇒ hiện lý do, KHÔNG ghi — R-14-04-38) → giao lõi NGOÀI giao dịch (route_not_configured ⇒ không ghi) → MỘT giao dịch: dòng mới + adm.Log + CommandRequest OK.
/// </summary>
public partial class NotificationLogService
{
    /// <inheritdoc />
    public Task<APIResponse<NotificationResendResultDTO>> Resend(NotificationResendCommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        return ResendCoreAsync(command.RequestId, command.LogId, other: false, newAddress: null, reason: null, ct);
    }

    /// <inheritdoc />
    public Task<APIResponse<NotificationResendResultDTO>> ResendOther(NotificationResendOtherCommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        return ResendCoreAsync(command.RequestId, command.LogId, other: true, command.NewAddress, command.Reason, ct);
    }

    /// <summary>Hàm làm gì: thân chung của hai nút gửi lại K74 (R-14-04-35…42) — xem chú thích lớp. Tác dụng phụ: lõi gửi tin; MỘT giao dịch ghi dòng mới + adm.Log + CommandRequest.</summary>
    private async Task<APIResponse<NotificationResendResultDTO>> ResendCoreAsync(string? rawRequestId, int? logId, bool other, string? newAddress, string? reason, CancellationToken ct)
    {
        try
        {
            var requestId = CommandRequestGuard.Normalize(rawRequestId);
            var invalid = CommandRequestGuard.ValidateRequestId<NotificationResendResultDTO>(requestId);
            if (invalid is not null)
                return invalid;
            var replay = await _guard.ReplayAsync<NotificationResendResultDTO>(requestId, NotificationLogRules.MsgResendNotAllowed, null, ct);
            if (replay is not null)
                return replay;
            if (logId is not { } id)
                return Fail(NotificationLogRules.CodeRequired, NotificationLogRules.MsgLogIdRequired, "LogId");

            var row = await _logs.GetByIdAsync(id, cancellationToken: ct);
            if (row is null)
                return Fail(NotificationLogRules.CodeNotFound, NotificationLogRules.MsgNotFound);   // R-14-04-1
            var settings = await SettingsAsync(ct);
            var chainStart = await ChainStartAsync(row, ct);
            var now = AppClock.Now;
            var followed = await _logs.AnyAsync(x => x.PreviousLogId == id, ct);
            if (followed)
                return Fail(NotificationLogRules.CodeBusy, NotificationLogRules.MsgBusy);   // R-14-04-40
            var allowed = other
                ? NotificationLogRules.CanResendOther(row, false, settings.RetryCount, settings.RetryWindowHours, chainStart, now)
                : NotificationLogRules.CanResend(row, false, settings.RetryCount, settings.RetryWindowHours, chainStart, now);
            if (!allowed)
                return Fail(NotificationLogRules.CodeResendNotAllowed, NotificationLogRules.MsgResendNotAllowed);   // R-14-04-35, 36

            var channel = (ENotificationChannel)row.Channel!.Value;
            var address = row.RecipientAddress;
            var reasonText = reason?.Trim() ?? string.Empty;
            if (other)
            {
                var invalidInput = ValidateOtherInput(channel, newAddress, reasonText, out address);
                if (invalidInput is not null)
                    return invalidInput;   // R-14-04-37, 42
            }

            await using var held = await _logs.TryAcquireSendLockAsync(NotificationLogRules.LockResource(row.HotelId, "L" + id.ToString(CultureInfo.InvariantCulture)), TimeSpan.Zero, ct);
            if (held is null || await _logs.AnyAsync(x => x.PreviousLogId == id, ct))
                return Fail(NotificationLogRules.CodeBusy, NotificationLogRules.MsgBusy);   // R-14-04-40

            var businessDate = (await _timeSystem.GetAsync(ct))?.Date;
            var targetReason = await _reader.CheckAsync(row.TriggerCode, row.ReservationId, row.ReservationRoomId, row.CustomerId, NotificationLogRules.TargetDateOf(row.DedupKey), businessDate, now, ct);
            if (targetReason is not null)
                return RejectReason(targetReason, channel);   // R-14-04-38: KHÔNG ghi dòng

            var attempt = row.AttemptNo + 1;
            var request = new NotificationSendRequest
            {
                HotelId = row.HotelId, TriggerCode = row.TriggerCode, Channel = channel, TemplateId = row.TemplateId ?? 0, CustomerId = row.CustomerId, Address = address,
                ReservationId = row.ReservationId, ReservationRoomId = row.ReservationRoomId, EInvoiceId = row.EInvoiceId, SourceEventId = row.SourceEventId, BatchId = row.BatchId,
                RenderContext = row.RenderContext, AttemptNo = attempt, PreviousLogId = id, IsManualResend = true, DedupKey = NotificationLogRules.AttemptKey(row.DedupKey, attempt),
                IdempotencyExtra = other ? NotificationLogRules.Hash(address ?? string.Empty) : null,   // đổi địa chỉ mới ⇒ khoá chống lặp mới ở lõi
                Values = await _reader.ReadValuesAsync(row.TriggerCode, row.ReservationId, row.ReservationRoomId, row.CustomerId, row.RenderContext, ct),
            };
            var composed = await _composer.ComposeAsync(request, ct);
            if (composed.Kind != NotificationComposeKind.Ready)
                return RejectReason(composed.ReasonCode ?? NotificationReasonCodes.DataUnreadable, channel);   // R-14-04-38

            var outcome = await _gateway.DispatchAsync(request, composed, ct);   // NGOÀI giao dịch
            if (outcome.IsRouteMissing)
                return Fail(NotificationLogRules.CodeNoProvider, NotificationLogRules.MsgNoProvider);   // R-14-04-38 [AI đề xuất]: không ghi dòng

            var newRow = NotificationLogRowFactory.Build(request, outcome.Status, outcome.ReasonCode, composed.Address, outcome.ErrorMessage, outcome.ProviderCode, outcome.ProviderMessageId, null, null, true, AppClock.Now);
            var result = new NotificationResendResultDTO { ResultCode = CommandRequestGuard.CodeOk, NewStatus = newRow.Status };
            var logLine = string.Format(CultureInfo.InvariantCulture, "{0}: dòng #{1}, kênh {2}", NotificationLogRules.ResendAction, id, channel.ToDisplayName())
                + (other ? " (tới địa chỉ khác), lý do: " + ChangeLogText.Quote(reasonText) : string.Empty);   // R-14-04-41: KHÔNG ghi địa chỉ
            try
            {
                await _transaction.ExecuteInTransactionAsync(async () =>
                {
                    await _logs.AddAsync(newRow, ct);
                    await _logService.AddLogAsync(nameof(NotificationLog), id, logLine);   // nhật ký TRƯỚC khi lưu
                    await _logs.SaveChangesAsync(ct);
                    result.NewLogId = newRow.Id;
                    await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
                }, cancellationToken: ct);
            }
            catch (DbUpdateException ex) when (ex.IsUniqueViolation())
            {
                return await _guard.ReplayAsync<NotificationResendResultDTO>(requestId, NotificationLogRules.MsgBusy, null, ct)
                    ?? Fail(NotificationLogRules.CodeBusy, NotificationLogRules.MsgBusy);   // khoá DedupKey / RequestId đã có (đồng thời)
            }

            var message = newRow.Status == (byte)ENotificationLogStatus.Sent ? NotificationLogRules.MsgResent : NotificationLogRules.MsgProviderFailed;
            return APIResponseWith<NotificationResendResultDTO>.StatusOk(result, message);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NotificationResendResultDTO>(ex); }
    }

    /// <summary>[Rule] R-14-04-37, 42: địa chỉ đúng dạng kênh của dòng nguồn (≤ 200); lý do 1…500 ký tự, không email / 9 chữ số liên tiếp.</summary>
    private static APIResponse<NotificationResendResultDTO>? ValidateOtherInput(ENotificationChannel channel, string? newAddress, string reason, out string? address)
    {
        address = (newAddress?.Trim().Length ?? 0) > NotificationLogRules.AddressMax ? null : NotificationLogRules.NormalizeAddress(channel, newAddress);
        if (address is null)
            return Fail(NotificationLogRules.CodeAddressInvalid, channel == ENotificationChannel.Email ? NotificationLogRules.MsgEmailInvalid : NotificationLogRules.MsgSmsInvalid, "NewAddress");
        if (reason.Length == 0)
            return Fail(NotificationLogRules.CodeRequired, NotificationLogRules.MsgReasonRequired, "Reason");
        if (reason.Length > NotificationLogRules.ReasonMax)
            return Fail(NotificationLogRules.CodeLength, NotificationLogRules.MsgReasonLength, "Reason");
        if (NotificationLogRules.ReasonHasPersonalData(reason))
            return Fail(NotificationLogRules.CodeReasonPersonal, NotificationLogRules.MsgReasonPersonal, "Reason");
        return null;
    }

    /// <summary>Hàm làm gì: đổi lý do không đủ điều kiện sang mã + câu hiện cho người dùng (bảng Ngoại lệ của F-14-04). Trả về: phản hồi từ chối (không lưu theo RequestId). Tác dụng phụ: không.</summary>
    private static APIResponse<NotificationResendResultDTO> RejectReason(string reasonCode, ENotificationChannel channel) => reasonCode switch
    {
        NotificationReasonCodes.StateChanged or NotificationReasonCodes.NoRecipient => Fail(NotificationLogRules.CodeStateChanged, NotificationLogRules.MsgStateChanged),
        NotificationReasonCodes.Expired => Fail(NotificationLogRules.CodeExpired, NotificationLogRules.MsgExpired),
        NotificationReasonCodes.NoConsent => Fail(NotificationLogRules.CodeNoConsent, NotificationLogRules.MsgNoConsent),
        NotificationReasonCodes.TemplateInactive => Fail(NotificationLogRules.CodeTemplateInactive, NotificationLogRules.MsgTemplateInactive),
        NotificationReasonCodes.Anonymized => Fail(NotificationLogRules.CodeAnonymized, NotificationLogRules.MsgAnonymized),
        NotificationReasonCodes.NoAddress => Fail(NotificationLogRules.CodeAddressInvalid, channel == ENotificationChannel.Email ? NotificationLogRules.MsgEmailInvalid : NotificationLogRules.MsgSmsInvalid),
        _ => Fail(NotificationLogRules.CodeDataUnreadable, NotificationLogRules.MsgDataUnreadable),
    };

    /// <summary>Hàm làm gì: phản hồi từ chối kèm mã ở <c>Data.ResultCode</c> (KHÔNG lưu CommandRequest ⇒ sửa rồi gửi lại cùng RequestId vẫn chạy). Trả về: phản hồi. Tác dụng phụ: không.</summary>
    private static APIResponse<NotificationResendResultDTO> Fail(string code, string message, string? field = null)
    {
        var response = APIResponseWith<NotificationResendResultDTO>.WithMessage(false, message, field);
        response.Data = new NotificationResendResultDTO { ResultCode = code };
        return response;
    }
}
