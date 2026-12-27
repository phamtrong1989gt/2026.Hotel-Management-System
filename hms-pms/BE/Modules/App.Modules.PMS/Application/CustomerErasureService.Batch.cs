using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần LÔ của <see cref="CustomerErasureService"/> — ẩn danh hoá theo lô, thao tác con của K71 (F-03-05 R-03-05-29…36; SM-09, DC-13, TX-16).
/// Quét «Lập danh sách» theo khoá Id; chia lô CF-10 theo Id tăng dần (lô k mang «RequestId#k»); MỖI dòng một giao dịch có khoá hàng (lô: nhận không chờ; khách: độc quyền có thời hạn) như ẩn danh hoá một khách (gate chạy lại SAU khoá, kiểm thời hạn lưu);
/// một dòng lỗi không hoàn lại dòng khác; lô kết thúc ⇒ nhật ký lô + EV-26. Chạy đồng bộ trong yêu cầu (như Housekeeping — decisions #40).
/// </summary>
public partial class CustomerErasureService
{
    /// <inheritdoc />
    /// <remarks>[Rule] R-03-05-29/31: ứng viên = khách của khách sạn đang mở, chưa ẩn danh, chưa gộp, <c>CreatedDate</c> trước «Tạo trước ngày»; quét 50 khách sau <c>AfterId</c> tới <c>SnapshotMaxId</c>; GATE-11 dạng tập kèm kiểm thời hạn lưu (R-03-05-30). Không ghi.</remarks>
    public async Task<APIResponse<CustomerAnonymizeCandidatePageDTO>> PreviewAnonymizeBatch(AnonymizeBatchPreviewCommand command, CancellationToken ct = default)
    {
        try
        {
            await EnsureWriteHotelAsync(command.HotelId, ct);
            if (command.CreatedBefore is not { } createdBefore || createdBefore.Date > CustomerRules.TodayVietnam())
                return APIResponseWith<CustomerAnonymizeCandidatePageDTO>.WithMessage(false, CustomerErasureRules.MsgCreatedBeforeInvalid, nameof(AnonymizeBatchPreviewCommand.CreatedBefore));

            var before = createdBefore.Date;
            Expression<Func<Customer, bool>> candidates = x => !x.IsAnonymized && x.MergedIntoId == null && x.CreatedDate < before;
            var snapshot = command.SnapshotMaxId
                ?? (await _repository.SearchTopAsync(1, candidates, q => q.OrderByDescending(x => x.Id), cancellationToken: ct)).FirstOrDefault()?.Id
                ?? 0;
            var after = command.AfterId ?? 0;

            var total = await _repository.CountAsync(CustomerQueries.And(candidates, x => x.Id <= snapshot), ct);
            var scannedBefore = await _repository.CountAsync(CustomerQueries.And(candidates, x => x.Id <= after && x.Id <= snapshot), ct);
            var page = await _repository.SearchTopAsync(CustomerErasureRules.ScanPageSize, CustomerQueries.And(candidates, x => x.Id > after && x.Id <= snapshot), q => q.OrderBy(x => x.Id), cancellationToken: ct);

            var dto = new CustomerAnonymizeCandidatePageDTO { SnapshotMaxId = snapshot, TotalCount = total, LastId = page.Count > 0 ? page[^1].Id : after };
            if (page.Count > 0)
            {
                var gate = await _gate.RunAsync(ECustomerGateOperation.Anonymize, page.Select(x => x.Id).ToList(), isBatch: true, ct);
                var blocked = gate.Issues.Where(x => x.Level == ECustomerGateLevel.Block).Select(x => x.CustomerId).ToHashSet();
                dto.Rows = page.Where(x => !blocked.Contains(x.Id)).Select(x => new CustomerAnonymizeCandidateDTO
                {
                    Id = x.Id,
                    FullName = x.FullName,
                    IdentificationCard = IdentityNumberMask.Apply(x.IdentificationCard),
                    Phone = x.Phone,
                    Email = x.Email,
                    CreatedDate = x.CreatedDate,
                    WarningCount = gate.Issues.Count(i => i.CustomerId == x.Id && i.Level == ECustomerGateLevel.Warn),
                }).ToList();
            }
            dto.ScannedCount = scannedBefore + page.Count;
            dto.IsFinished = page.Count < CustomerErasureRules.ScanPageSize || dto.ScannedCount >= total;
            return APIResponseWith<CustomerAnonymizeCandidatePageDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<CustomerAnonymizeCandidatePageDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] RequestId gốc ≤ 58, không «#» (lô k = «gốc#k» — R-03-05-34); lý do (R-03-05-3); tập chọn khác rỗng, ≤ 5000 [AI-PROPOSED], MỌI khách thuộc khách sạn đang mở (khác ⇒ 403);
    /// KHÔNG ERR-LIMIT theo CF-10 (R-03-05-32). Gửi lại cùng RequestId ⇒ dùng lại lô đã tạo, chỉ chạy dòng chưa có kết quả.
    /// [Side-effect] INSERT BatchOperation / BatchOperationItem; mỗi dòng như <see cref="Anonymize"/> (mang BatchId); lô kết thúc ⇒ nhật ký lô + EV-26.
    /// </remarks>
    public async Task<APIResponse<CustomerAnonymizeBatchResultDTO>> AnonymizeBatch(AnonymizeBatchCommand command, CancellationToken ct = default)
    {
        try
        {
            var hotelId = await EnsureWriteHotelAsync(command.HotelId, ct);
            var root = CommandRequestGuard.Normalize(command.RequestId);
            if (CommandRequestGuard.ValidateRequestId<CustomerAnonymizeBatchResultDTO>(root) is { } badId)
                return badId;
            if (root.Length > CustomerErasureRules.BatchRequestIdMaxLength || root.Contains('#'))
                return APIResponseWith<CustomerAnonymizeBatchResultDTO>.WithMessage(false, CustomerErasureRules.MsgBatchRequestIdInvalid, CommandRequestGuard.FieldRequestId);
            var reason = CustomerErasureRules.NormalizeReason(command.Reason);
            if (CustomerErasureRules.ValidateReason(reason, CustomerErasureRules.MsgAnonymizeReasonRequired) is { } badReason)
                return Refuse<CustomerAnonymizeBatchResultDTO>(badReason.Message, nameof(AnonymizeBatchCommand.Reason), badReason.Code);

            var ids = (command.CustomerIds ?? []).Where(x => x > 0).Distinct().Order().ToList();
            if (ids.Count == 0)
                return APIResponseWith<CustomerAnonymizeBatchResultDTO>.WithMessage(false, CustomerErasureRules.MsgSelectionRequired, nameof(AnonymizeBatchCommand.CustomerIds));
            if (ids.Count > CustomerErasureRules.BatchMaxCustomers)
                return APIResponseWith<CustomerAnonymizeBatchResultDTO>.WithMessage(false, CustomerErasureRules.MsgBatchTooLarge, nameof(AnonymizeBatchCommand.CustomerIds));
            // [Guard] Mọi khách của tập chọn thuộc khách sạn đang mở (R-03-05-34): khách sạn khác ⇒ 403; không còn ⇒ «Dữ liệu không tồn tại».
            if ((await _repository.GetByIdsAsync(ids, ct)).Count != ids.Count)
                return APIResponseWith<CustomerAnonymizeBatchResultDTO>.WithMessage(false, ResponseMessages.NotFound, nameof(AnonymizeBatchCommand.CustomerIds));

            var hotel = await _hotels.GetByIdAsync(hotelId, cancellationToken: ct);
            var size = Math.Max(1, hotel?.MaxRoomsPerReservation ?? 100);   // CF-10
            var batches = await EnsureBatchesAsync(root, ids.Chunk(size).ToList(), ct);
            if (batches is null)
                return APIResponseWith<CustomerAnonymizeBatchResultDTO>.WithMessage(false, CustomerRules.StateChangedMessage);

            var items = await _batchItems.GetByBatchIdsAsync(batches.Select(x => x.Id).ToList(), tracking: true, ct);
            var elsewhere = await RunBatchesAsync(batches, items, reason, hotel?.BatchChunkSize ?? 50, await LockTimeoutAsync(ct), ct);
            return BatchResponse(BatchResult(root, batches, items, elsewhere));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<CustomerAnonymizeBatchResultDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-03-05-33: chỉ dòng Lỗi chạy lại, cập nhật CHÍNH lô; lô có dòng Lỗi quay lại Đang chạy rồi đóng lại theo kết quả mới. Lý do nhập lại [AI-PROPOSED].</remarks>
    public async Task<APIResponse<CustomerAnonymizeBatchResultDTO>> RetryAnonymizeBatch(RetryAnonymizeBatchCommand command, CancellationToken ct = default)
    {
        try
        {
            var hotelId = await EnsureWriteHotelAsync(command.HotelId, ct);
            var root = CommandRequestGuard.Normalize(command.BatchRequestId);
            if (root.Length == 0 || root.Length > CustomerErasureRules.BatchRequestIdMaxLength || root.Contains('#'))
                return APIResponseWith<CustomerAnonymizeBatchResultDTO>.WithMessage(false, CustomerErasureRules.MsgBatchRequestIdInvalid, nameof(RetryAnonymizeBatchCommand.BatchRequestId));
            var reason = CustomerErasureRules.NormalizeReason(command.Reason);
            if (CustomerErasureRules.ValidateReason(reason, CustomerErasureRules.MsgAnonymizeReasonRequired) is { } badReason)
                return Refuse<CustomerAnonymizeBatchResultDTO>(badReason.Message, nameof(RetryAnonymizeBatchCommand.Reason), badReason.Code);

            var batches = (await _batches.GetByRootRequestIdAsync(root, tracking: true, ct))
                .Where(x => x.OperationType == CustomerErasureRules.OperationAnonymize).ToList();
            if (batches.Count == 0)
                return APIResponseWith<CustomerAnonymizeBatchResultDTO>.WithMessage(false, CustomerErasureRules.MsgBatchNotFound, nameof(RetryAnonymizeBatchCommand.BatchRequestId));

            var items = await _batchItems.GetByBatchIdsAsync(batches.Select(x => x.Id).ToList(), tracking: true, ct);
            var failed = items.Where(x => x.Result == EBatchItemResult.Error).ToList();
            var claimedReset = true;
            if (failed.Count > 0)
            {
                claimedReset = await _transaction.ExecuteInTransactionAsync(async () =>
                {
                    // [Guard] «Nhận» mọi lô có dòng Lỗi trước khi đặt lại (A-129 mục 6): lần chạy khác đang giữ ⇒ không đặt lại gì.
                    foreach (var batchId in failed.Select(x => x.BatchId).Distinct().Order())
                    {
                        if (!await _locks.TryClaimBatchAsync(batchId, ct))
                            return false;
                    }
                    foreach (var item in failed)
                        await _batchItems.ReloadEntityAsync(item, ct);
                    failed = failed.Where(x => x.Result == EBatchItemResult.Error).ToList();
                    foreach (var item in failed)
                    {
                        item.Result = EBatchItemResult.NotProcessed;
                        item.ResultCode = null;
                        _batchItems.Update(item);
                    }
                    foreach (var batch in batches.Where(b => failed.Any(i => i.BatchId == b.Id)))
                    {
                        batch.Status = EBatchStatus.Running;
                        batch.UpdatedDate = AppClock.Now;
                        batch.UpdatedUser = _currentUser.UserId;
                        await _logService.AddLogAsync("BatchOperation", batch.Id, $"AnonymizeCustomer (lô): thử lại {failed.Count(i => i.BatchId == batch.Id)} dòng lỗi");
                        _batches.Update(batch);
                    }
                    await _batches.SaveChangesAsync(ct);
                    return true;
                }, cancellationToken: ct);
            }
            if (!claimedReset)
                return BatchResponse(BatchResult(root, batches, items, runningElsewhere: true));

            var hotel = await _hotels.GetByIdAsync(hotelId, cancellationToken: ct);
            var elsewhere = await RunBatchesAsync(batches, items, reason, hotel?.BatchChunkSize ?? 50, await LockTimeoutAsync(ct), ct);
            return BatchResponse(BatchResult(root, batches, items, elsewhere));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<CustomerAnonymizeBatchResultDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: lấy / tạo các lô «gốc#k» (Đang chạy, ExpectedDate trống — R-03-05-34) kèm dòng Chưa xử lý. Tham số: mã gốc; các phần (Id tăng dần); token huỷ.
    /// Trả về: các lô theo k, hoặc <c>null</c> khi một lần gửi song song đang tạo. Tác dụng phụ: INSERT lô + dòng + MỘT dòng nhật ký «tạo lô» (Id lô thật) mỗi lô, trong MỘT giao dịch.
    /// </summary>
    private async Task<List<BatchOperation>?> EnsureBatchesAsync(string root, List<int[]> parts, CancellationToken ct)
    {
        var codes = parts.Select((_, i) => CustomerErasureRules.SubRequestId(root, i + 1)).ToList();
        var existing = (await _batches.GetByRootRequestIdAsync(root, tracking: true, ct)).Where(x => x.RequestId != null).ToDictionary(x => x.RequestId!, StringComparer.Ordinal);
        if (existing.Count > 0)
            return existing.Values.Where(x => x.OperationType == CustomerErasureRules.OperationAnonymize).OrderBy(x => x.Id).ToList();   // gửi lại: dùng NGUYÊN lô đã tạo

        try
        {
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var now = AppClock.Now;
                for (var k = 0; k < parts.Count; k++)
                {
                    var batch = new BatchOperation
                    {
                        OperationType = CustomerErasureRules.OperationAnonymize,
                        Status = EBatchStatus.Running,
                        RequestId = codes[k],
                        ExpectedDate = null,
                        CreatedDate = now,
                        CreatedUser = _currentUser.UserId,
                    };
                    await _batches.AddAsync(batch, ct);
                    await _batches.SaveChangesAsync(ct);   // cần Id lô cho dòng + nhật ký
                    await _logService.AddLogAsync("BatchOperation", batch.Id, $"AnonymizeCustomer (lô): tạo lô {codes[k]} — {parts[k].Length} khách");
                    var itemNo = 0;
                    await _batchItems.AddRangeAsync(parts[k].Select(customerId => new BatchOperationItem
                    {
                        BatchId = batch.Id,
                        ItemNo = ++itemNo,
                        TargetId = customerId,
                        Result = EBatchItemResult.NotProcessed,
                    }).ToList(), ct);
                    await _batchItems.SaveChangesAsync(ct);
                    existing[codes[k]] = batch;
                }
            }, cancellationToken: ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            _logger.LogWarning("Lô ẩn danh hoá {RequestId} đang được tạo bởi lần gửi song song", root);
            return null;
        }
        return codes.Select(x => existing[x]).ToList();
    }

    /// <summary>
    /// Hàm làm gì: chạy các lô Đang chạy theo Id, mỗi lô các dòng Chưa xử lý theo ItemNo, nhóm CF-11 (TX-16); xong mỗi lô ⇒ đóng lô. Tham số: lô; dòng (đang theo dõi); lý do; CF-11; thời hạn khoá khách; token huỷ.
    /// Trả về: <c>true</c> khi có lô đang được một lần chạy KHÁC giữ (A-129 mục 6 — lần này dừng lô đó, không ghi thêm). Tác dụng phụ: ghi CSDL.
    /// </summary>
    private async Task<bool> RunBatchesAsync(List<BatchOperation> batches, List<BatchOperationItem> items, string reason, int chunkSize, TimeSpan lockTimeout, CancellationToken ct)
    {
        var elsewhere = false;
        foreach (var batch in batches.Where(x => x.Status == EBatchStatus.Running).OrderBy(x => x.Id))
        {
            var pending = items.Where(x => x.BatchId == batch.Id && x.Result == EBatchItemResult.NotProcessed).OrderBy(x => x.ItemNo).ToList();
            var claimed = true;
            foreach (var part in pending.Chunk(Math.Max(1, chunkSize)))
            {
                foreach (var item in part)
                {
                    ct.ThrowIfCancellationRequested();
                    claimed = await RunRowAsync(batch, item, reason, lockTimeout, ct);
                    if (!claimed)
                        break;
                }
                if (!claimed)
                    break;
            }
            if (!claimed || !await CloseBatchAsync(batch, items.Where(x => x.BatchId == batch.Id).ToList(), reason, ct))
                elsewhere = true;
        }
        return elsewhere;
    }

    /// <summary>
    /// Hàm làm gì: MỘT dòng = MỘT giao dịch TX-09 (R-03-05-33): «nhận» lô (khoá hàng BatchOperation không chờ — A-129 mục 6) → đọc lại dòng dưới khoá, CHỈ xử lý dòng còn Chưa xử lý →
    /// khoá độc quyền hàng khách (bận ⇒ dòng Lỗi ERR-BUSY) → đọc lại khách, chạy lại GATE-11 (kèm thời hạn lưu) SAU khi giữ khoá; vướng chặn / đã khoá ⇒ Bỏ qua kèm mã;
    /// hợp lệ ⇒ ghi như ẩn danh một khách (EV-24 mang BatchId) và kết quả dòng CÙNG giao dịch. Lỗi ⇒ dòng Lỗi (ngoài giao dịch đã rollback), bỏ thay đổi đang theo dõi, không dừng lô.
    /// Trả về: <c>false</c> khi lô đang bị lần chạy khác giữ (không ghi gì).
    /// </summary>
    private async Task<bool> RunRowAsync(BatchOperation batch, BatchOperationItem item, string reason, TimeSpan lockTimeout, CancellationToken ct)
    {
        var touched = new List<object>();
        try
        {
            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                if (!await _locks.TryClaimBatchAsync(batch.Id, ct))
                    return false;
                await _batchItems.ReloadEntityAsync(item, ct);   // lần chạy khác có thể đã xử lý dòng này
                if (item.Result != EBatchItemResult.NotProcessed || item.ResultCode != null)
                    return true;

                var targetId = (int)item.TargetId;
                string? skip = await _locks.LockCustomersAsync([targetId], lockTimeout, ct) ? null : "NOT_FOUND";
                var customer = skip == null ? await _repository.GetByIdAsync(targetId, asNoTracking: false, cancellationToken: ct) : null;
                if (skip == null)
                    skip = customer == null ? "NOT_FOUND" : CustomerRules.IsReadOnly(customer) ? CustomerErasureRules.CodeCustomerLocked : null;
                if (customer != null && skip == null)
                {
                    touched.Add(customer);
                    var gate = await _gate.RunAsync(ECustomerGateOperation.Anonymize, [customer.Id], isBatch: true, ct);
                    skip = gate.Issues.FirstOrDefault(x => x.Level == ECustomerGateLevel.Block)?.Code;
                }

                item.Result = skip == null ? EBatchItemResult.Processed : EBatchItemResult.Skipped;
                item.ResultCode = skip is { Length: > 50 } ? skip[..50] : skip;
                _batchItems.Update(item);
                if (skip != null)
                {
                    await _batchItems.SaveChangesAsync(ct);
                    return true;
                }
                await ApplyAnonymizeAsync(customer!, reason, batch.Id, ct, touched);   // lưu kết quả dòng CÙNG lần lưu hồ sơ
                return true;
            }, cancellationToken: ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var busy = ex is CustomerLockTimeoutException;
            if (busy)
                _logger.LogInformation("Lô ẩn danh hoá {BatchId} dòng {ItemNo}: khách đang bị khoá (ERR-BUSY)", batch.Id, item.ItemNo);
            else
                _logger.LogError(ex, "Lô ẩn danh hoá {BatchId} dòng {ItemNo} lỗi khi ghi", batch.Id, item.ItemNo);
            foreach (var entity in touched)
                await DiscardAsync(entity, ct);
            item.Result = EBatchItemResult.Error;
            item.ResultCode = busy ? CustomerErasureRules.CodeBusy : CustomerErasureRules.CodeBatchRowError;
            _batchItems.Update(item);
            await _batchItems.SaveChangesAsync(ct);
            return true;
        }
    }

    /// <summary>
    /// Hàm làm gì: đóng lô MỘT lần (A-129 mục 6): trong giao dịch «nhận» lô, đọc lại lô + dòng; lô không còn Đang chạy (lần chạy khác đã đóng) hoặc còn dòng chưa chạy ⇒ không làm gì;
    /// ngược lại Hoàn tất / Hoàn tất có lỗi (SM-09), MỘT dòng nhật ký lô (số dòng + lý do) TRƯỚC khi lưu, rồi EV-26 SAU mọi EV-24 của các dòng (R-03-05-35).
    /// Trả về: <c>false</c> khi lô đang bị lần chạy khác giữ.
    /// </summary>
    private async Task<bool> CloseBatchAsync(BatchOperation batch, List<BatchOperationItem> items, string reason, CancellationToken ct)
        => await _transaction.ExecuteInTransactionAsync(async () =>
        {
            if (!await _locks.TryClaimBatchAsync(batch.Id, ct))
                return false;
            await _batches.ReloadEntityAsync(batch, ct);
            foreach (var item in items)
                await _batchItems.ReloadEntityAsync(item, ct);
            if (batch.Status != EBatchStatus.Running || items.Any(x => x.Result == EBatchItemResult.NotProcessed && x.ResultCode == null))
                return true;   // đã đóng ở lần chạy khác, hoặc còn dòng chưa chạy — không đóng hai lần

            var processed = items.Count(x => x.Result == EBatchItemResult.Processed);
            var skipped = items.Count(x => x.Result == EBatchItemResult.Skipped);
            var errors = items.Count(x => x.Result == EBatchItemResult.Error);
            var now = AppClock.Now;
            batch.Status = errors > 0 ? EBatchStatus.CompletedWithErrors : EBatchStatus.Completed;
            batch.UpdatedDate = now;
            batch.UpdatedUser = _currentUser.UserId;
            await _logService.AddLogAsync("BatchOperation", batch.Id, CustomerErasureRules.BatchLogLine(processed, skipped, errors, reason));
            _batches.Update(batch);
            await _batches.SaveChangesAsync(ct);
            await _events.PublishAsync(new CustomerAnonymizeBatchFinishedEvent(batch.HotelId, batch.Id, batch.OperationType, batch.Status, processed, skipped, errors, now), ct);
            return true;
        }, cancellationToken: ct);

    /// <summary>Hàm làm gì: bỏ thay đổi CHƯA lưu của một thực thể đang theo dõi sau khi giao dịch đã rollback (để lần lưu sau trong cùng yêu cầu không ghi nhầm hồ sơ đã che).</summary>
    private async Task DiscardAsync(object entity, CancellationToken ct)
    {
        try
        {
            await _repository.ReloadEntityAsync(entity, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Không bỏ được thay đổi chưa lưu sau dòng lô lỗi");
        }
    }

    private static CustomerAnonymizeBatchResultDTO BatchResult(string root, List<BatchOperation> batches, List<BatchOperationItem> items, bool runningElsewhere)
    {
        var codes = batches.ToDictionary(x => x.Id);
        var rows = items.OrderBy(x => x.BatchId).ThenBy(x => x.ItemNo).Select(x => new CustomerAnonymizeBatchItemDTO
        {
            BatchId = x.BatchId,
            BatchRequestId = codes.TryGetValue(x.BatchId, out var b) ? b.RequestId ?? string.Empty : string.Empty,
            BatchStatus = codes.TryGetValue(x.BatchId, out var s) ? s.Status : EBatchStatus.Running,
            ItemNo = x.ItemNo,
            CustomerId = (int)x.TargetId,
            Result = x.Result,
            ResultName = x.Result.ToDisplayName(),
            ResultCode = x.ResultCode,
        }).ToList();
        return new CustomerAnonymizeBatchResultDTO
        {
            RequestId = root,
            Items = rows,
            ProcessedCount = rows.Count(x => x.Result == EBatchItemResult.Processed),
            SkippedCount = rows.Count(x => x.Result == EBatchItemResult.Skipped),
            ErrorCount = rows.Count(x => x.Result == EBatchItemResult.Error),
            RunningElsewhere = runningElsewhere,
        };
    }

    private static APIResponse<CustomerAnonymizeBatchResultDTO> BatchResponse(CustomerAnonymizeBatchResultDTO result)
        => result.RunningElsewhere
            ? APIResponseWith<CustomerAnonymizeBatchResultDTO>.StatusOk(result, CustomerErasureRules.MsgBatchRunningElsewhere)
            : APIResponseWith<CustomerAnonymizeBatchResultDTO>.StatusOk(result);
}
