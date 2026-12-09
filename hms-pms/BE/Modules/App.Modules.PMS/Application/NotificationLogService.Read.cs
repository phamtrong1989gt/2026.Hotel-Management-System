using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Phần ĐỌC của <see cref="NotificationLogService"/>: M1 (danh sách + chip), danh mục, M2 (chi tiết). Một lần đọc KHÔNG tạo / sửa / xoá dòng nào (R-14-04-51).</summary>
public partial class NotificationLogService
{
    private static readonly string[] _sortableFields = [nameof(NotificationLog.CreatedDate), nameof(NotificationLog.SentDate), nameof(NotificationLog.Status), nameof(NotificationLog.TriggerCode)];

    /// <inheritdoc />
    public async Task<APIResponse<List<NotificationLogDTO>>> SearchPagedAsync(NotificationLogSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(command);
            if (command.PageSize > NotificationLogRules.MaxPageSize)
                return Reject<List<NotificationLogDTO>>(NotificationLogRules.MsgPageSizeInvalid, "PageSize");   // R-14-04-52
            var (predicate, error) = await BuildPredicateAsync(command.FromDate, command.ToDate, command.TriggerCode, command.Channel, command.Status, command.ReasonCode, command.SearchText, ct);
            if (error is not null)
                return Reject<List<NotificationLogDTO>>(error.Value.Message, error.Value.Field);

            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableFields);
            var ascending = ListStandard.IsAscending(command.SortType);
            var page = await _logs.SearchPagedAsync(
                Math.Max(1, command.PageIndex), ListStandard.ClampPageSize(command.PageSize, NotificationLogRules.DefaultPageSize, NotificationLogRules.MaxPageSize), predicate!,
                q => sortBy.Length == 0 ? q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id) : q.OrderByDynamic(sortBy, ascending).ThenByDescending(x => x.Id),
                cancellationToken: ct);
            var rows = page.Data ?? [];
            var references = await BookingReferencesAsync(rows, ct);
            var items = rows.Select(x => ToDto(new NotificationLogDTO(), x, references)).ToList();
            return APIResponse<List<NotificationLogDTO>>.CreatePaged(items, page.Total, page.PageSize, page.PageIndex);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<NotificationLogDTO>>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<List<StatusCountDTO<ENotificationLogStatus>>>> Count(NotificationLogCountCommand command, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(command);
            var (predicate, error) = await BuildPredicateAsync(command.FromDate, command.ToDate, command.TriggerCode, command.Channel, null, command.ReasonCode, command.SearchText, ct);
            if (error is not null)
                return Reject<List<StatusCountDTO<ENotificationLogStatus>>>(error.Value.Message, error.Value.Field);
            var raw = await _logs.CountByStatusAsync(predicate!, ct);
            var counts = raw.ToDictionary(x => (ENotificationLogStatus)x.Key, x => x.Value);
            return APIResponseWith<List<StatusCountDTO<ENotificationLogStatus>>>.StatusOk(StatusCountBuilder.Build(counts,
                [ENotificationLogStatus.Sent, ENotificationLogStatus.Failed, ENotificationLogStatus.Skipped, ENotificationLogStatus.Bounced], includeUnlisted: false));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<ENotificationLogStatus>>>(ex); }
    }

    /// <inheritdoc />
    public Task<APIResponse<NotificationLogCatalogDTO>> Catalog(CancellationToken ct = default)
    {
        var data = new NotificationLogCatalogDTO
        {
            ReasonCodes = NotificationReasonCodes.All.Select(x => new NotificationReasonOptionDTO { Code = x.Key, Name = x.Value }).ToList(),
            AlertTriggerCodes = NotificationLogRules.AlertTriggers.ToList(),
        };
        return Task.FromResult(APIResponseWith<NotificationLogCatalogDTO>.StatusOk(data));
    }

    /// <inheritdoc />
    public async Task<APIResponse<NotificationLogDetailDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var row = await _logs.GetByIdAsync(id, cancellationToken: ct);
            if (row is null)
                return Reject<NotificationLogDetailDTO>(NotificationLogRules.MsgNotFound);   // R-14-04-1
            var references = await BookingReferencesAsync([row], ct);
            var dto = ToDto(new NotificationLogDetailDTO(), row, references);
            dto.TemplateId = row.TemplateId;
            dto.ReservationRoomId = row.ReservationRoomId;
            dto.EInvoiceId = row.EInvoiceId;
            dto.CustomerId = row.CustomerId;
            dto.ErrorMessage = row.ErrorMessage;
            dto.ProviderCode = row.ProviderCode;
            dto.ProviderMessageId = row.ProviderMessageId;
            dto.RenderedSubject = row.RenderedSubject;
            dto.RenderedBody = row.RenderedBody;
            dto.SourceEventId = row.SourceEventId;
            dto.BatchId = row.BatchId;
            dto.PreviousLogId = row.PreviousLogId;
            dto.IsHighAlert = row.IsHighAlert;
            dto.FollowUpLogId = (await _logs.SearchAsync(predicate: x => x.PreviousLogId == id, orderBy: q => q.OrderBy(x => x.Id), select: x => (int?)x.Id, cancellationToken: ct)).FirstOrDefault();
            var settings = await SettingsAsync(ct);
            var chainStart = await ChainStartAsync(row, ct);
            var now = AppClock.Now;
            dto.CanResend = NotificationLogRules.CanResend(row, dto.FollowUpLogId is not null, settings.RetryCount, settings.RetryWindowHours, chainStart, now);
            dto.CanResendOther = NotificationLogRules.CanResendOther(row, dto.FollowUpLogId is not null, settings.RetryCount, settings.RetryWindowHours, chainStart, now);
            return APIResponseWith<NotificationLogDetailDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NotificationLogDetailDTO>(ex); }
    }

    /// <summary>
    /// [Rule] R-14-04-51, 52: khoảng ngày bắt buộc (≤ 92 ngày), các bộ lọc bằng; ô tìm ≥ 3 ký tự: địa chỉ CHỨA chuỗi (chuỗi toàn số chuẩn hoá như SMS) HOẶC chuỗi BẰNG một BookingReference (tra qua đơn).
    /// Trả về: biểu thức hoặc lỗi (câu, ô). Tác dụng phụ: tối đa một lần đọc đơn.
    /// </summary>
    private async Task<(Expression<Func<NotificationLog, bool>>? Predicate, (string Message, string Field)? Error)> BuildPredicateAsync(string? fromDate, string? toDate, string? trigger, ENotificationChannel? channel,
        ENotificationLogStatus? status, string? reason, string? searchText, CancellationToken ct)
    {
        var rangeError = NotificationLogRules.ValidateRange(fromDate, toDate, out var from, out var to);
        if (rangeError is not null)
            return (null, (rangeError.Value.Message, rangeError.Value.Field));
        var search = string.IsNullOrWhiteSpace(searchText) ? null : searchText.Trim();
        if (search is not null && search.Length < 3)
            return (null, (NotificationLogRules.MsgSearchTooShort, "SearchText"));

        var triggerCode = string.IsNullOrWhiteSpace(trigger) ? null : trigger.Trim();
        byte? channelValue = channel is null ? null : (byte)channel.Value;
        byte? statusValue = status is null ? null : (byte)status.Value;
        var reasonCode = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        string? address = null;
        List<int?> reservationIds = [];
        if (search is not null)
        {
            address = NotificationLogRules.NormalizeSearch(search);
            var reference = search;
            reservationIds = (await _reservations.SearchAsync(predicate: x => x.BookingReference == reference, select: x => (int?)x.Id, cancellationToken: ct)).ToList();
        }

        Expression<Func<NotificationLog, bool>> predicate = x => x.CreatedDate >= from && x.CreatedDate < to
            && (triggerCode == null || x.TriggerCode == triggerCode)
            && (channelValue == null || x.Channel == channelValue)
            && (statusValue == null || x.Status == statusValue)
            && (reasonCode == null || x.ReasonCode == reasonCode)
            && (address == null || (x.RecipientAddress != null && x.RecipientAddress.Contains(address)) || reservationIds.Contains(x.ReservationId));
        return (predicate, null);
    }

    /// <summary>Hàm làm gì: tra mã đặt phòng của các đơn trên trang (một truy vấn). Tác dụng phụ: một lần đọc.</summary>
    private async Task<Dictionary<int, string>> BookingReferencesAsync(IReadOnlyCollection<NotificationLog> rows, CancellationToken ct)
    {
        var ids = rows.Where(x => x.ReservationId != null).Select(x => x.ReservationId!.Value).Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<int, string>();
        var list = await _reservations.SearchAsync(predicate: x => ids.Contains(x.Id), select: x => new { x.Id, x.BookingReference }, cancellationToken: ct);
        return list.ToDictionary(x => x.Id, x => x.BookingReference);
    }

    /// <summary>[Rule] R-14-04-30: tuổi của chuỗi tính từ dòng gửi đầu (DedupKey gốc bỏ hậu tố).</summary>
    private async Task<DateTime> ChainStartAsync(NotificationLog row, CancellationToken ct)
    {
        var baseKey = NotificationLogRules.BaseKey(row.DedupKey);
        if (baseKey == row.DedupKey)
            return row.CreatedDate;
        return (await _logs.SearchAsync(predicate: x => x.DedupKey == baseKey, select: x => (DateTime?)x.CreatedDate, cancellationToken: ct)).FirstOrDefault() ?? row.CreatedDate;
    }

    /// <summary>Hàm làm gì: chép cột lưới (không DedupKey / RenderContext — R-14-04-53) sang DTO. Tác dụng phụ: không.</summary>
    private static T ToDto<T>(T dto, NotificationLog row, IReadOnlyDictionary<int, string> references) where T : NotificationLogDTO
    {
        dto.Id = row.Id;
        dto.CreatedDate = row.CreatedDate;
        dto.TriggerCode = row.TriggerCode;
        dto.TriggerName = TriggerName(row.TriggerCode);
        dto.Channel = row.Channel is null ? null : (ENotificationChannel)row.Channel.Value;
        dto.Status = (ENotificationLogStatus)row.Status;
        dto.ReasonCode = row.ReasonCode;
        dto.ReasonName = NotificationReasonCodes.NameOf(row.ReasonCode);
        dto.RecipientAddress = row.RecipientAddress;
        dto.IsAddressMasked = row.IsAddressMasked;
        dto.ReservationId = row.ReservationId;
        dto.BookingReference = row.ReservationId is { } rid && references.TryGetValue(rid, out var reference) ? reference : null;
        dto.AttemptNo = row.AttemptNo;
        dto.IsManualResend = row.IsManualResend;
        dto.SentDate = row.SentDate;
        return dto;
    }
}
