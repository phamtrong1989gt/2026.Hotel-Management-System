using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Phần NHẬT KÝ ĐÓNG NGÀY (F-11-04; chỉ đọc — R-11-04-1, 26) của <see cref="NightAuditService"/>: không khoá, không ghi, không nhật ký lõi.</summary>
public sealed partial class NightAuditService
{
    private static readonly string[] _sortableLogFields = ["Id", "Date", "CreatedDate", "Action"];

    /// <inheritdoc />
    /// <remarks>[Rule] R-11-04-18…21: lọc khoảng ngày theo <c>Date</c> (một đầu được), Loại 0 / 1 / 2; sắp mặc định <c>Id</c> giảm dần; 50 / tối đa 100; trang vượt ⇒ rỗng + tổng.</remarks>
    public async Task<APIResponse<List<NightAuditLogDTO>>> SearchPagedAsync(NightAuditLogSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            if (ValidateLogFilter<List<NightAuditLogDTO>>(command) is { } invalid)
                return invalid;

            var predicate = LogPredicate(command, withAction: true);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableLogFields);
            var ascending = ListStandard.IsAscending(command.SortType);
            var size = ListStandard.ClampPageSize(command.PageSize, NightAuditRules.DefaultPageSize, NightAuditRules.MaxPageSize);
            var index = Math.Max(command.PageIndex, 1);
            var data = await _logs.SearchPagedAsync(
                index, size, predicate,
                q => string.IsNullOrEmpty(sortBy) ? q.OrderByDescending(x => x.Id) : q.OrderByDynamic(sortBy, ascending).ThenByDescending(x => x.Id),
                cancellationToken: ct);
            var rows = (data.Data ?? []).Select(ToDto<NightAuditLogDTO>).ToList();
            await NameAsync(rows, ct);
            var response = APIResponse<List<NightAuditLogDTO>>.CreatePaged(rows, data.Total, size, index);
            if (rows.Count == 0 && (data.Total ?? 0) == 0)
                response.Message = NightAuditRules.MsgLogEmpty;   // R-11-04-21
            return response;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<NightAuditLogDTO>>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<NightAuditActionCountDTO>> CountByAction(NightAuditLogSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            if (ValidateLogFilter<NightAuditActionCountDTO>(command) is { } invalid)
                return invalid;

            // A-123(3) / review: đếm trong CSDL theo từng Loại (cùng lọc ngày, bỏ lọc Loại).
            var data = new NightAuditActionCountDTO
            {
                Close = await _logs.CountAsync(LogPredicate(command, withAction: false, ENightAuditAction.Close), ct),
                Reopen = await _logs.CountAsync(LogPredicate(command, withAction: false, ENightAuditAction.Reopen), ct),
                SetDate = await _logs.CountAsync(LogPredicate(command, withAction: false, ENightAuditAction.SetDate), ct),
            };
            data.All = data.Close + data.Reopen + data.SetDate;
            return APIResponseWith<NightAuditActionCountDTO>.StatusOk(data);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NightAuditActionCountDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-11-04-11…17: khách sạn khác ⇒ 403 (H1, repository có phạm vi); không có ⇒ «Dữ liệu không tồn tại». Tóm tắt kiểm tách dòng; tên người theo lõi.</remarks>
    public async Task<APIResponse<NightAuditLogDetailDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var row = await _logs.GetByIdAsync(id, cancellationToken: ct);
            if (row is null)
                return APIResponseWith<NightAuditLogDetailDTO>.WithMessage(false, NightAuditRules.MsgNotFound);

            var dto = ToDto<NightAuditLogDetailDTO>(row);
            dto.SummaryLines = NightAuditSummary.Parse(row.CheckSummary);
            var names = await UserNamesAsync(dto.SummaryLines.SelectMany(x => x.ByUser).Where(x => x.UserId is not null).Select(x => x.UserId!.Value).Append(dto.UserId), ct);
            dto.UserName = names.GetValueOrDefault(dto.UserId, dto.UserId.ToString(System.Globalization.CultureInfo.InvariantCulture));
            foreach (var user in dto.SummaryLines.SelectMany(x => x.ByUser).Where(x => x.UserId is not null))
                user.UserName = names.GetValueOrDefault(user.UserId!.Value);
            return APIResponseWith<NightAuditLogDetailDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NightAuditLogDetailDTO>(ex); }
    }

    /// <summary>[Rule] R-11-04-20: Từ ngày &gt; Đến ngày ⇒ RANGE_INVALID; Loại ngoài 0 / 1 / 2 ⇒ FILTER_INVALID; KHÔNG đọc dữ liệu.</summary>
    private static APIResponse<TResult>? ValidateLogFilter<TResult>(NightAuditLogSearchPagedCommand command)
    {
        if (command.ActionFilter is { } action && (action < (int)ENightAuditAction.Close || action > (int)ENightAuditAction.SetDate))
            return APIResponseWith<TResult>.WithMessage(false, NightAuditRules.MsgFilterInvalid, nameof(command.ActionFilter));
        if (command.FromDate is { } from && command.ToDate is { } to && from.Date > to.Date)
            return APIResponseWith<TResult>.WithMessage(false, NightAuditRules.MsgRangeInvalid, nameof(command.FromDate));
        return null;
    }

    private static Expression<Func<NightAuditLog, bool>> LogPredicate(NightAuditLogSearchPagedCommand command, bool withAction, ENightAuditAction? only = null)
    {
        var from = command.FromDate?.Date;
        var before = command.ToDate?.Date.AddDays(1);
        var action = only ?? (withAction && command.ActionFilter is { } value ? (ENightAuditAction?)(ENightAuditAction)(byte)value : null);
        return x => (from == null || x.Date >= from) && (before == null || x.Date < before) && (action == null || x.Action == action);
    }

    private static TDto ToDto<TDto>(NightAuditLog row) where TDto : NightAuditLogDTO, new()
    {
        var hasCheck = row.Action == ENightAuditAction.Close && row.CheckCount is not null;
        return new TDto
        {
            Id = row.Id, Date = row.Date, Action = row.Action, UserId = row.UserId, CreatedDate = row.CreatedDate, Note = row.Note, PreviousDate = row.PreviousDate,
            HasCheckData = hasCheck, CheckCount = row.CheckCount, WarningCount = row.WarningCount,
            HighWarningCount = hasCheck ? NightAuditSummary.HighWarningCount(row.CheckSummary) : null,
            CheckDurationMs = row.CheckDurationMs, SealTransactionCount = row.SealTransactionCount, SealRevenue = row.SealRevenue, SealPayment = row.SealPayment, SealCash = row.SealCash,
        };
    }

    private async Task NameAsync(List<NightAuditLogDTO> rows, CancellationToken ct)
    {
        var names = await UserNamesAsync(rows.Select(x => x.UserId), ct);
        foreach (var row in rows)
            row.UserName = names.GetValueOrDefault(row.UserId, row.UserId.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}
