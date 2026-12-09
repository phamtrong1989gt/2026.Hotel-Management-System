using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

public partial class EInvoiceLogService
{
    /// <inheritdoc />
    /// <remarks>[Rule] R-09-06-21…23: dòng log của khách sạn, CreatedDate giảm; KHÔNG trả payload (chỉ cờ HasPayload — R-09-06-26). [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<EInvoiceProviderLogListItemDTO>>> LogSearchPagedAsync(EInvoiceProviderLogSearchCommand command, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(command);
            if (command.CreatedFrom is { } f && command.CreatedTo is { } t && f.Date > t.Date)
                return Reject<List<EInvoiceProviderLogListItemDTO>>(EInvoiceLogRules.MsgDateRange);
            List<int>? invoiceIds = null;
            var number = command.InvoiceNumber?.Trim();
            if (!string.IsNullOrEmpty(number))
                invoiceIds = await _invoices.SearchAsync(x => x.InvoiceNumber != null && x.InvoiceNumber.Contains(number), select: x => x.Id, cancellationToken: ct);
            var invoiceId = command.EInvoiceId;
            var action = command.Action;
            var success = command.IsSuccess;
            var from = command.CreatedFrom?.Date;
            var to = command.CreatedTo?.Date.AddDays(1);
            var pageIndex = Math.Max(command.PageIndex, 1);
            var pageSize = ListStandard.ClampPageSize(command.PageSize, EInvoiceLogRules.DefaultPageSize, EInvoiceLogRules.MaxPageSize);
            // Chiếu cột: KHÔNG nạp RequestPayload / ResponsePayload (chỉ cờ có / không) — R-09-06-26.
            var page = await _providerLogs.SearchPagedAsync(pageIndex, pageSize,
                x => (invoiceId == null || x.EInvoiceId == invoiceId) && (invoiceIds == null || invoiceIds.Contains(x.EInvoiceId))
                    && (action == null || x.Action == action) && (success == null || x.IsSuccess == success)
                    && (from == null || x.CreatedDate >= from) && (to == null || x.CreatedDate < to),
                q => q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id),
                x => new EInvoiceProviderLog
                {
                    Id = x.Id, HotelId = x.HotelId, EInvoiceId = x.EInvoiceId, Action = x.Action, AttemptNo = x.AttemptNo, IsSuccess = x.IsSuccess, CreatedDate = x.CreatedDate, CreatedUser = x.CreatedUser,
                    RequestPayload = x.RequestPayload != null && x.RequestPayload != string.Empty ? "1" : null,
                    ResponsePayload = x.ResponsePayload != null && x.ResponsePayload != string.Empty ? "1" : null,
                },
                cancellationToken: ct);
            var logs = page.Data ?? [];
            var ids = logs.Select(x => x.EInvoiceId).Distinct().ToList();
            var numbers = ids.Count == 0 ? new Dictionary<int, string?>()
                : (await _invoices.SearchAsync(x => ids.Contains(x.Id), select: x => new { x.Id, x.InvoiceNumber }, cancellationToken: ct)).ToDictionary(x => x.Id, x => x.InvoiceNumber);
            var names = await UserNamesAsync(logs.Select(x => x.CreatedUser), ct);
            var items = logs.Select(x => new EInvoiceProviderLogListItemDTO
            {
                Id = x.Id, EInvoiceId = x.EInvoiceId, InvoiceDisplayNumber = EInvoiceRules.DisplayNumber(numbers.GetValueOrDefault(x.EInvoiceId), x.EInvoiceId), Action = x.Action, AttemptNo = x.AttemptNo,
                IsSuccess = x.IsSuccess, HasPayload = x.RequestPayload is not null || x.ResponsePayload is not null, CreatedDate = x.CreatedDate, CreatedUser = x.CreatedUser,
                CreatedUserName = names.GetValueOrDefault(x.CreatedUser),
            }).ToList();
            return APIResponse<List<EInvoiceProviderLogListItemDTO>>.CreatePaged(items, page.Total, page.PageSize > 0 ? page.PageSize : pageSize, page.PageIndex > 0 ? page.PageIndex : pageIndex);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<EInvoiceProviderLogListItemDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-09-06-23…26: dòng của khách sạn khác / không có ⇒ «Dữ liệu không tồn tại»; không có payload ⇒ NO_PAYLOAD (không ghi nhật ký); có ⇒ ghi MỘT dòng adm.Log (mã dòng log, mã hoá đơn, khách sạn —
    /// KHÔNG nội dung) RỒI trả nguyên văn đã cắt 20000 ký tự. Log máy chủ khi lỗi không kèm payload (ngoại lệ không chứa nội dung). [Side-effect] INSERT adm.Log (lõi).
    /// </remarks>
    public async Task<APIResponse<EInvoiceProviderPayloadDTO>> ViewPayload(int id, CancellationToken ct = default)
    {
        try
        {
            var log = await _providerLogs.GetByIdAsync(id, cancellationToken: ct);
            if (log is null)
                return Reject<EInvoiceProviderPayloadDTO>(EInvoiceLogRules.MsgNotFound);
            if (string.IsNullOrEmpty(log.RequestPayload) && string.IsNullOrEmpty(log.ResponsePayload))
                return Reject<EInvoiceProviderPayloadDTO>(EInvoiceLogRules.MsgNoPayload);

            var number = (await _invoices.SearchAsync(x => x.Id == log.EInvoiceId, select: x => x.InvoiceNumber, cancellationToken: ct)).FirstOrDefault();
            // R-09-06-25 / 26: nhật ký TRƯỚC khi trả — người + thời điểm do lõi ghi; chỉ mã dòng log, mã hoá đơn, khách sạn.
            await _logService.AddLogAsync(nameof(EInvoiceProviderLog), log.Id,
                $"{EInvoiceLogRules.LogActionViewPayload}: xem nội dung gửi và nhận của dòng nhật ký {log.Id}, hoá đơn {log.EInvoiceId}, khách sạn {log.HotelId}");
            var (request, requestCut) = EInvoiceLogRules.Truncate(log.RequestPayload);
            var (response, responseCut) = EInvoiceLogRules.Truncate(log.ResponsePayload);
            return APIResponseWith<EInvoiceProviderPayloadDTO>.StatusOk(new EInvoiceProviderPayloadDTO
            {
                Id = log.Id, EInvoiceId = log.EInvoiceId, InvoiceDisplayNumber = EInvoiceRules.DisplayNumber(number, log.EInvoiceId), Action = log.Action, IsSuccess = log.IsSuccess, CreatedDate = log.CreatedDate,
                RequestPayload = request, RequestTruncated = requestCut, ResponsePayload = response, ResponseTruncated = responseCut,
            });
        }
        catch (Exception ex) when (ex is Domain.HotelScope.HotelAccessDeniedException or Domain.HotelScope.HotelReferenceNotFoundException)
        {
            return Reject<EInvoiceProviderPayloadDTO>(EInvoiceLogRules.MsgNotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<EInvoiceProviderPayloadDTO>(ex); }
    }
}
