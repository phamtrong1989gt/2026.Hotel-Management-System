using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Tab «Nhật ký thao tác hàng loạt» của đơn (M06-F11-VIEW_LOG, R-06-11-39) + bảng kết quả của MỘT lô — chỉ đọc, phân trang ở máy chủ, chỉ lô MOD-06 của khách sạn đang mở.</summary>
public partial class ReservationBatchService
{
    /// <summary>Số dòng mỗi trang mặc định / tối đa của tab nhật ký lô.</summary>
    private const int LogPageSizeDefault = 20;
    private const int LogPageSizeMax = 100;

    /// <inheritdoc />
    public async Task<APIResponse<List<ReservationBatchDTO>>> SearchBatches(ReservationBatchLogCommand command, CancellationToken ct = default)
    {
        try
        {
            var reservation = await FindReservationAsync(command.ReservationId, ct);
            if (reservation is null)
                return APIResponseWith<List<ReservationBatchDTO>>.WithMessage(false, ReservationBatchRules.MsgNotFound, nameof(command.ReservationId));
            var pageIndex = Math.Max(command.PageIndex, 1);
            var pageSize = ListStandard.ClampPageSize(command.PageSize, LogPageSizeDefault, LogPageSizeMax);
            var statuses = command.Status.Distinct().ToList();
            if (statuses.Any(x => !Enum.IsDefined(x)))
                return APIResponseWith<List<ReservationBatchDTO>>.WithMessage(false, "Trạng thái lô không hợp lệ", nameof(command.Status));   // CR-11: giá trị chưa khai ⇒ từ chối an toàn
            var reservationId = reservation.Id;
            var page = await _batches.SearchPagedAsync(pageIndex, pageSize,
                x => x.ReservationId == reservationId && x.OperationType.StartsWith(ReservationBatchRules.TypePrefix) && (statuses.Count == 0 || statuses.Contains(x.Status)),
                q => q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id), cancellationToken: ct);
            var batches = page.Data ?? [];
            var counts = await _counts.CountBatchItemsAsync(batches.Select(x => x.Id).ToList(), ct);   // GROUP BY ở SQL, không nạp mọi dòng
            var rows = batches.Select(x => new ReservationBatchDTO
            {
                BatchId = x.Id,
                OperationType = ReservationBatchRules.ParseType(x.OperationType) ?? EReservationBatchOperation.CheckIn,
                Status = x.Status, ExpectedDate = x.ExpectedDate, CreatedDate = x.CreatedDate, CreatedUser = x.CreatedUser, UpdatedDate = x.UpdatedDate,
                Total = counts.TryGetValue(x.Id, out var c) ? c.Total : 0,
                Processed = counts.TryGetValue(x.Id, out var p) ? p.Processed : 0,
                Errors = counts.TryGetValue(x.Id, out var e) ? e.Errors : 0,
            }).ToList();
            return APIResponse<List<ReservationBatchDTO>>.CreatePaged(rows, page.Total, page.PageSize > 0 ? page.PageSize : pageSize, page.PageIndex > 0 ? page.PageIndex : pageIndex);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ReservationBatchDTO>>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<ReservationBatchResultDTO>> GetBatch(int batchId, CancellationToken ct = default)
    {
        try
        {
            var batch = await FindBatchAsync(batchId, ct);
            if (batch is null || await FindReservationAsync(batch.ReservationId ?? 0, ct) is null)
                return Refuse<ReservationBatchResultDTO>("NOT_FOUND", ReservationBatchRules.MsgNotFound, nameof(batchId));
            var batches = await SiblingsAsync(batch, ct);
            var items = await _items.GetByBatchIdsAsync(batches.Select(x => x.Id).ToList(), tracking: false, ct);
            var result = await BuildResultAsync(batches, items, null, false, ct);
            if (ReservationBatchRules.ParseType(batch.OperationType) == EReservationBatchOperation.ImportGuests && result.Held > 0)
                await FillHoldContentAsync(batch, result, ct);
            return APIResponseWith<ReservationBatchResultDTO>.StatusOk(result);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationBatchResultDTO>(ex); }
    }
}
