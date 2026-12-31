using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Phần «Nhật ký Hotel Link» (F-16-08): chỉ đọc; danh sách không đọc hai cột dữ liệu gửi nhận (R-16-08-4).</summary>
public sealed partial class ChannelSyncService
{
    public const int DefaultLogPageSize = 20;
    public const int MaxLogPageSize = 100;
    public const string MsgLogNotFound = "Dữ liệu không tồn tại";

    public async Task<APIResponse<List<ChannelSyncLogDTO>>> SearchLogs(ChannelSyncLogSearchPagedCommand model, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(model);
            var from = model.AtFrom?.Date;
            var to = model.AtTo?.Date.AddDays(1);
            var (op, user) = (model.Op, model.User);
            var range = string.IsNullOrWhiteSpace(model.Range) ? null : model.Range.Trim();
            model.Message = model.Message?.Trim();
            // Kết quả, Ghi chú trùng tên cột ⇒ bộ tìm của lõi lo; bốn ô còn lại tên khác cột nên ghép thêm.
            var predicate = SearchBuilder.BuildPredicate<ChannelSyncLog, ChannelSyncLogSearchPagedCommand>(model,
                x => (from == null || x.CreatedDate >= from) && (to == null || x.CreatedDate < to) && (op == null || x.Operation == op) && (user == null || x.CreatedUser == user)
                    && (range == null || x.Scope.Contains(range)));
            var page = await _logs.SearchPagedAsync(
                Math.Max(1, model.PageIndex), ListStandard.ClampPageSize(model.PageSize, DefaultLogPageSize, MaxLogPageSize),
                predicate,
                q => q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id),
                x => new ChannelSyncLog
                {
                    Id = x.Id, CreatedDate = x.CreatedDate, CreatedUser = x.CreatedUser, Operation = x.Operation, Scope = x.Scope, ItemCount = x.ItemCount, Result = x.Result, Message = x.Message,
                },
                ct);
            var rows = page.Data ?? [];
            var names = await UserNamesAsync(rows.Select(x => x.CreatedUser), ct);
            return APIResponse<List<ChannelSyncLogDTO>>.CreatePaged(rows.Select(x => Fill(new ChannelSyncLogDTO(), x, names)).ToList(), page.Total, page.PageSize, page.PageIndex);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ChannelSyncLogDTO>>(ex); }
    }

    public async Task<APIResponse<ChannelSyncLogDetailDTO>> GetLog(int id, CancellationToken ct = default)
    {
        try
        {
            if (await _logs.GetByIdAsync(id, cancellationToken: ct) is not { } row)
                return Reject<ChannelSyncLogDetailDTO>(MsgLogNotFound);
            var data = Fill(new ChannelSyncLogDetailDTO(), row, await UserNamesAsync([row.CreatedUser], ct));
            (data.RequestPayload, data.ResponsePayload) = (row.RequestPayload, row.ResponsePayload);
            return APIResponseWith<ChannelSyncLogDetailDTO>.StatusOk(data);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ChannelSyncLogDetailDTO>(ex); }
    }

    public async Task<APIResponse<List<ChannelSyncLogUserDTO>>> LogUsers(CancellationToken ct = default)
    {
        try
        {
            var ids = await _logs.GetActorIdsAsync(ct);
            var names = await UserNamesAsync(ids, ct);
            return APIResponseWith<List<ChannelSyncLogUserDTO>>.StatusOk(ids.Append(0).Distinct().OrderBy(x => x)
                .Select(x => new ChannelSyncLogUserDTO { Id = x, Name = names.GetValueOrDefault(x, string.Empty) }).Where(x => x.Name.Length > 0).ToList());
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ChannelSyncLogUserDTO>>(ex); }
    }

    private static T Fill<T>(T dto, ChannelSyncLog row, IReadOnlyDictionary<int, string> names) where T : ChannelSyncLogDTO
    {
        dto.Id = row.Id;
        dto.At = row.CreatedDate;
        dto.Op = row.Operation;
        dto.User = names.GetValueOrDefault(row.CreatedUser, string.Empty);
        dto.Range = row.Scope;
        dto.Cells = row.ItemCount;
        dto.Result = row.Result;
        dto.Message = row.Message;
        return dto;
    }
}
