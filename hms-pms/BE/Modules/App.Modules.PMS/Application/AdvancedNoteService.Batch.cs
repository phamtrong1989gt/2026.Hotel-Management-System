using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần THAO TÁC HÀNG LOẠT của <see cref="AdvancedNoteService"/> (R-01-05-21…23, PRD 5.9–5.11): BatchDelete · BatchActivate · BatchDeactivate qua <see cref="IBatchActionExecutor"/> của lõi — nhật ký lô = MỘT dòng tổng kết do executor ghi
/// (KHÔNG <c>AddLogAsync</c> trong <c>PerRow</c>; PRD 9.15 / DEVIATION D2 đã chốt 2026-11-22). Danh mục dùng chung nên executor nạp dòng bằng <c>Set&lt;AdvancedNote&gt;()</c> không bị lọc khách sạn; sau lô làm mới cache danh mục (R51 / R53.I).
/// </summary>
public partial class AdvancedNoteService
{
    /// <summary>Xoá THẬT hàng loạt ghi chú nâng cao — dòng còn <c>RoomAdvancedNote</c> tham chiếu bị loại (IN_USE), dòng hợp lệ vẫn xoá (R-01-05-22).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100) + <c>ConfirmIrreversible = true</c> bắt buộc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng (thành công / thất bại kèm mã).</returns>
    /// <remarks>
    /// [Rule] Cùng luật với <see cref="Delete"/> (đối xứng — R57): <c>Validate</c> đếm <c>RoomAdvancedNote.AdvancedNoteId</c> bằng MỘT truy vấn gom cho cả lô; dòng còn tham chiếu ⇒ IN_USE "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ nguyên;
    /// dòng không còn ⇒ NOT_FOUND (do executor). Đếm ở bước kiểm của executor, TRƯỚC giao dịch xoá của lô — khe hở nhỏ chấp nhận (không khoá ngoại vật lý, A-60) [AI-PROPOSED].
    /// [Side-effect] Atomic: lỗi bất ngờ ở một dòng thì cả lô rollback; MỘT dòng <c>adm.Log</c> tổng kết do executor ghi (decisions #12); làm mới cache danh mục sau lô (R53.I).
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeleteAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        var response = await _batchExecutor.RunAsync<AdvancedNote>(req,
            new BatchActionConfig<AdvancedNote>
            {
                ActionName = "BatchDelete",
                Atomic = true,
                Irreversible = true,
                MaxSize = MaxBatchSize,
                Validate = async (entities, ctx, c) =>
                {
                    var counts = await _roomAdvancedNoteRepository.CountByAdvancedNoteAsync(entities.Select(e => e.Id).ToList(), c);   // MỘT truy vấn gom cho cả lô
                    return entities
                        .Where(e => counts.ContainsKey(e.Id))
                        .ToDictionary(e => e.Id, e => new BatchActionFailure { Id = e.Id, Message = InUseMessage(counts[e.Id]), Code = "IN_USE" });
                },
                PerRow = (entity, ctx, c) =>
                {
                    _repository.Delete(entity);
                    return Task.CompletedTask;
                },
                AuditAction = "BatchDelete AdvancedNote"
            }, ct);

        await ReloadCacheAsync(response, ct);
        return response;
    }

    /// <summary>Đặt Sử dụng hàng loạt — <c>Status = true</c> từng dòng, bỏ qua dòng đã Sử dụng (R-01-05-23).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Không cần xác nhận; non-atomic, idempotent (<c>IsAlreadyInTargetState</c>); điền UpdatedDate / UpdatedUser từ <c>ctx.Now</c> / <c>ctx.ActorId</c> (R53.O, R-01-05-15). Tầng 3 tuỳ chỉnh vì bộ đặt sẵn đòi <c>Status</c> enum (model.yaml batchActions).
    /// [Side-effect] MỘT dòng <c>adm.Log</c> tổng kết do executor ghi; làm mới cache danh mục sau lô.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        var response = await _batchExecutor.RunAsync<AdvancedNote>(req,
            new BatchActionConfig<AdvancedNote>
            {
                ActionName = "BatchActivate",
                Atomic = false,
                Irreversible = false,
                MaxSize = MaxBatchSize,
                IsAlreadyInTargetState = entity => entity.Status,
                PerRow = (entity, ctx, c) =>
                {
                    entity.Status = true;
                    entity.UpdatedDate = ctx.Now;
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    return Task.CompletedTask;
                },
                AuditAction = "BatchActivate AdvancedNote"
            }, ct);

        await ReloadCacheAsync(response, ct);
        return response;
    }

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>Status = false</c> từng dòng, bỏ qua dòng đã Ngừng (R-01-05-23).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Máy chủ KHÔNG ép cờ xác nhận — bước cảnh báo M6 (<see cref="CountReferencesBatch"/> + MỘT hộp chung) là của giao diện; từ chối ở M6 ⇒ giao diện KHÔNG gọi hàm này (R-01-05-23, decisions #11).
    /// Non-atomic, idempotent; điền UpdatedDate / UpdatedUser từ <c>ctx</c>. [Side-effect] MỘT dòng <c>adm.Log</c> tổng kết do executor ghi; làm mới cache danh mục sau lô.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        var response = await _batchExecutor.RunAsync<AdvancedNote>(req,
            new BatchActionConfig<AdvancedNote>
            {
                ActionName = "BatchDeactivate",
                Atomic = false,
                Irreversible = false,
                MaxSize = MaxBatchSize,
                IsAlreadyInTargetState = entity => !entity.Status,
                PerRow = (entity, ctx, c) =>
                {
                    entity.Status = false;
                    entity.UpdatedDate = ctx.Now;
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    return Task.CompletedTask;
                },
                AuditAction = "BatchDeactivate AdvancedNote"
            }, ct);

        await ReloadCacheAsync(response, ct);
        return response;
    }

    /// <summary>
    /// Hàm làm gì: làm mới cache danh mục sau một lô — chỉ khi có dòng ĐÃ commit (lô per-row bị huỷ giữa chừng vẫn có dòng đã lưu — R53.I).
    /// </summary>
    /// <param name="response">Kết quả lô.</param>
    /// <param name="ct">Mã thông báo huỷ (không dùng để nạp lại — nạp lại không theo token đã huỷ).</param>
    private async Task ReloadCacheAsync(APIResponse<BatchActionResult> response, CancellationToken ct)
    {
        if (!(response?.Data).HasCommittedRows()) return;
        try
        {
            await _cache.ExecuteAsync(ECacheAction.Reload, null);   // vá gói categoryData.AdvancedNotes sau lô (R51 / R53.I)
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogWarning(ex, "Làm mới cache danh mục AdvancedNotes sau thao tác hàng loạt thất bại"); }   // R50.C: không nuốt huỷ
    }
}
