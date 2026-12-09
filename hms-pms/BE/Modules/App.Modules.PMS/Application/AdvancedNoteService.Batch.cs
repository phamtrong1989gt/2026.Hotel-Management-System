using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần THAO TÁC HÀNG LOẠT của <see cref="AdvancedNoteService"/> (R-01-05-21…23, PRD 5.9–5.11): BatchDelete · BatchActivate · BatchDeactivate qua <see cref="IBatchActionExecutor"/> của lõi — nhật ký lô = MỘT dòng tổng kết do executor ghi
/// (KHÔNG <c>AddLogAsync</c> trong <c>PerRow</c>; PRD 9.15 / DEVIATION D2 đã chốt 2026-11-22). Danh mục THEO KHÁCH SẠN (A-97, R-01-05-21): executor nạp dòng bằng <c>Set&lt;AdvancedNote&gt;()</c> đã có bộ lọc phạm vi của <c>OperationalContext</c> ⇒ dòng khách sạn khác không được nạp (lỗi dòng NOT_FOUND, giữ nguyên). KHÔNG cache danh mục.
/// </summary>
public partial class AdvancedNoteService
{
    /// <summary>Xoá THẬT hàng loạt ghi chú nâng cao — dòng còn <c>RoomAdvancedNote</c> tham chiếu bị loại (IN_USE), dòng hợp lệ vẫn xoá (R-01-05-22).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100) + <c>ConfirmIrreversible = true</c> bắt buộc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng (thành công / thất bại kèm mã).</returns>
    /// <remarks>
    /// [Rule] Cùng luật với <see cref="Delete"/> (đối xứng — R57): <c>ValidateInTransaction</c> đếm <c>RoomAdvancedNote.AdvancedNoteId</c> bằng MỘT truy vấn gom cho cả lô TRONG giao dịch xoá của lô (lõi chạy lô mức <c>Serializable</c> —
    /// phòng mới gắn nhãn không chen được giữa lúc đếm và lúc xoá; A-140 C3, lessons #26, PRD 9.11); dòng còn tham chiếu ⇒ IN_USE "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ nguyên, các dòng còn lại vẫn xoá;
    /// dòng không còn ⇒ NOT_FOUND (do executor). Bế tắc / lỗi lúc ghi ⇒ cả lô lùi (Atomic).
    /// [Side-effect] Atomic: lỗi bất ngờ ở một dòng thì cả lô rollback; MỘT dòng <c>adm.Log</c> tổng kết do executor ghi (decisions #12).
    /// </remarks>
    public Task<APIResponse<BatchActionResult>> BatchDeleteAsync(BatchActionRequest req, CancellationToken ct = default)
        => _batchExecutor.RunAsync<AdvancedNote>(req,
            new BatchActionConfig<AdvancedNote>
            {
                ActionName = "BatchDelete",
                Atomic = true,
                Irreversible = true,
                MaxSize = MaxBatchSize,
                ValidateInTransaction = async (entities, ctx, c) =>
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
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // deadlock ⇒ CONCURRENT_WRITE, concurrency token ⇒ ERR-STATE (review A-140 nhóm 2 mục 5 / 6; dùng chung với nhóm 3)
                AuditAction = "BatchDelete AdvancedNote"
            }, ct);

    /// <summary>Đặt Sử dụng hàng loạt — <c>Status = true</c> từng dòng, bỏ qua dòng đã Sử dụng (R-01-05-23).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Không cần xác nhận; non-atomic, idempotent (<c>IsAlreadyInTargetState</c>); điền UpdatedDate / UpdatedUser từ <c>ctx.Now</c> / <c>ctx.ActorId</c> (R53.O, R-01-05-15). Tầng 3 tuỳ chỉnh vì bộ đặt sẵn đòi <c>Status</c> enum (model.yaml batchActions).
    /// [Side-effect] MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default)
        => _batchExecutor.RunAsync<AdvancedNote>(req,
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
                    entity.UpdatedDate = CatalogEditStamp.Next(entity.UpdatedDate, entity.CreatedDate, ctx.Now);   // mốc luôn tăng dù đồng hồ lùi (review A-140 nhóm 2 mục 4)
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    return Task.CompletedTask;
                },
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // deadlock ⇒ CONCURRENT_WRITE, concurrency token ⇒ ERR-STATE (review A-140 nhóm 2 mục 5 / 6; dùng chung với nhóm 3)
                AuditAction = "BatchActivate AdvancedNote"
            }, ct);

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>Status = false</c> từng dòng, bỏ qua dòng đã Ngừng (R-01-05-23).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Máy chủ KHÔNG ép cờ xác nhận — bước cảnh báo M6 (<see cref="CountReferencesBatch"/> + MỘT hộp chung) là của giao diện; từ chối ở M6 ⇒ giao diện KHÔNG gọi hàm này (R-01-05-23, decisions #11).
    /// Non-atomic, idempotent; điền UpdatedDate / UpdatedUser từ <c>ctx</c>. [Side-effect] MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default)
        => _batchExecutor.RunAsync<AdvancedNote>(req,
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
                    entity.UpdatedDate = CatalogEditStamp.Next(entity.UpdatedDate, entity.CreatedDate, ctx.Now);   // mốc luôn tăng dù đồng hồ lùi (review A-140 nhóm 2 mục 4)
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    return Task.CompletedTask;
                },
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // deadlock ⇒ CONCURRENT_WRITE, concurrency token ⇒ ERR-STATE (review A-140 nhóm 2 mục 5 / 6; dùng chung với nhóm 3)
                AuditAction = "BatchDeactivate AdvancedNote"
            }, ct);
}
