using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần THAO TÁC HÀNG LOẠT của <see cref="FloorService"/> (R-02-03-12/13/14, PRD 5.12–5.14): BatchDelete · BatchActivate · BatchDeactivate qua <see cref="IBatchActionExecutor"/> của lõi — nhật ký lô = MỘT dòng tổng kết do executor ghi (KHÔNG <c>AddLogAsync</c> trong <c>PerRow</c>; PRD 9.18 / DEVIATION D2).
/// Executor nạp dòng bằng <c>Set&lt;Floor&gt;()</c> của <c>OperationalContext</c> nên bộ lọc phạm vi khách sạn (lớp 1) làm dòng của khách sạn khác thành NOT_FOUND; ghi qua <c>_repository.Update / Delete</c> (có phạm vi, lớp 2). Không cache danh mục để làm mới (entity theo khách sạn).
/// </summary>
public partial class FloorService
{
    /// <summary>Xoá THẬT hàng loạt tầng — dòng còn phòng tham chiếu bị loại (IN_USE), dòng hợp lệ vẫn xoá (R-02-03-14).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100) + <c>ConfirmIrreversible = true</c> bắt buộc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng (thành công / thất bại kèm mã).</returns>
    /// <remarks>
    /// [Rule] Cùng luật với <see cref="Delete"/> (đối xứng — R57): <c>Validate</c> đếm <c>Room.FloorId</c> bằng MỘT truy vấn gom cho cả lô; dòng còn phòng ⇒ IN_USE "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ nguyên;
    /// dòng không còn (hoặc thuộc khách sạn khác — không thấy được) ⇒ NOT_FOUND (do executor). Đếm ở bước kiểm của executor, TRƯỚC giao dịch xoá của lô — khe hở nhỏ chấp nhận (không khoá ngoại vật lý, A-60) [AI-PROPOSED].
    /// [Side-effect] Atomic: lỗi bất ngờ ở một dòng thì cả lô rollback; MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeleteAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<Floor>(req,
            new BatchActionConfig<Floor>
            {
                ActionName = "BatchDelete",
                Atomic = true,
                Irreversible = true,
                MaxSize = MaxBatchSize,
                Validate = async (entities, ctx, c) =>
                {
                    var rooms = await _roomRepository.CountByFloorAsync(entities.Select(e => e.Id).ToList(), c);   // MỘT truy vấn gom cho cả lô
                    return entities
                        .Where(e => TotalOf(rooms, e.Id) > 0)
                        .ToDictionary(e => e.Id, e => new BatchActionFailure { Id = e.Id, Message = InUseMessage(TotalOf(rooms, e.Id)), Code = "IN_USE" });
                },
                PerRow = (entity, ctx, c) =>
                {
                    _repository.Delete(entity);
                    return Task.CompletedTask;
                },
                AuditAction = "BatchDelete Floor"
            }, ct);
    }

    /// <summary>Đặt Sử dụng hàng loạt — <c>Status = true</c> từng dòng, bỏ qua dòng đã Sử dụng; dòng dưới khu vực Ngừng sử dụng bị chặn PARENT_INACTIVE theo dòng (R-02-03-11, R-02-03-15).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Không cần xác nhận; non-atomic, idempotent (<c>IsAlreadyInTargetState</c>); <c>Validate</c> (chạy TRƯỚC bước bỏ qua dòng đã ở đúng trạng thái nên CHỈ xét dòng đang Ngừng sử dụng) đọc <c>Status</c> các khu vực của cả lô bằng MỘT truy vấn gom (không N lần);
    /// dòng có khu vực cha tìm thấy mà đang Ngừng sử dụng ⇒ PARENT_INACTIVE «Hãy dùng lại khu vực [Mã] trước», các dòng khác vẫn bật (decisions #16). Khu vực cha không còn (dữ liệu lệch) ⇒ không chặn [AI-PROPOSED].
    /// Điền UpdatedDate / UpdatedUser từ <c>ctx.Now</c> / <c>ctx.ActorId</c> (R53.O, R-02-03-16). Tầng 3 tuỳ chỉnh vì bộ đặt sẵn đòi <c>Status</c> enum (GAP G4). [Side-effect] MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<Floor>(req,
            new BatchActionConfig<Floor>
            {
                ActionName = "BatchActivate",
                Atomic = false,
                Irreversible = false,
                MaxSize = MaxBatchSize,
                Validate = async (entities, ctx, c) =>
                {
                    var inactiveRows = entities.Where(e => !e.Status).ToList();   // dòng đã Sử dụng ⇒ coi là xong (bỏ qua ở IsAlreadyInTargetState), không chặn
                    if (inactiveRows.Count == 0) return new Dictionary<int, BatchActionFailure>();
                    var zones = await ZoneInfosAsync(inactiveRows.Select(e => e.ZoneId).ToList(), c);   // MỘT truy vấn gom trạng thái khu vực cho cả lô
                    var failures = new Dictionary<int, BatchActionFailure>();
                    foreach (var row in inactiveRows)
                    {
                        if (zones.TryGetValue(row.ZoneId, out var zone) && !zone.Status)
                            failures[row.Id] = new BatchActionFailure { Id = row.Id, Message = ParentInactiveOnActivateMessage(zone.Code), Code = "PARENT_INACTIVE" };
                    }
                    return failures;
                },
                IsAlreadyInTargetState = entity => entity.Status,
                PerRow = (entity, ctx, c) =>
                {
                    entity.Status = true;
                    entity.UpdatedDate = ctx.Now;
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    return Task.CompletedTask;
                },
                AuditAction = "BatchActivate Floor"
            }, ct);
    }

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>Status = false</c> từng dòng, bỏ qua dòng đã Ngừng; dòng còn phòng đang Sử dụng bị chặn CHILD_ACTIVE (R-02-03-12).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Mỗi dòng áp ĐÚNG luật như <see cref="Edit"/>: <c>Validate</c> (chạy TRƯỚC bước bỏ qua dòng đã ở đúng trạng thái nên CHỈ xét dòng đang Sử dụng) đếm phòng ĐANG Sử dụng bằng MỘT truy vấn gom; dòng còn ⇒ CHILD_ACTIVE nêu số phòng,
    /// các dòng khác vẫn xử lý. Máy chủ KHÔNG ép cờ xác nhận — bước cảnh báo M6 (<see cref="CountReferencesBatch"/> + MỘT hộp chung) là của giao diện; từ chối ở M6 ⇒ giao diện KHÔNG gọi hàm này (R-02-03-13) [AI-PROPOSED; NEEDS CONFIRMATION: Q3].
    /// Non-atomic, idempotent; điền UpdatedDate / UpdatedUser từ <c>ctx</c>. [Side-effect] MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<Floor>(req,
            new BatchActionConfig<Floor>
            {
                ActionName = "BatchDeactivate",
                Atomic = false,
                Irreversible = false,
                MaxSize = MaxBatchSize,
                Validate = async (entities, ctx, c) =>
                {
                    var activeRows = entities.Where(e => e.Status).ToList();   // dòng đã Ngừng sử dụng ⇒ coi là xong (bỏ qua ở IsAlreadyInTargetState), không chặn
                    if (activeRows.Count == 0) return new Dictionary<int, BatchActionFailure>();
                    var rooms = await _roomRepository.CountByFloorAsync(activeRows.Select(e => e.Id).ToList(), c);   // MỘT truy vấn gom cho cả lô
                    return activeRows
                        .Where(e => ActiveOf(rooms, e.Id) > 0)
                        .ToDictionary(e => e.Id, e => new BatchActionFailure { Id = e.Id, Message = ChildActiveMessage(ActiveOf(rooms, e.Id)), Code = "CHILD_ACTIVE" });
                },
                IsAlreadyInTargetState = entity => !entity.Status,
                PerRow = (entity, ctx, c) =>
                {
                    entity.Status = false;
                    entity.UpdatedDate = ctx.Now;
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    return Task.CompletedTask;
                },
                AuditAction = "BatchDeactivate Floor"
            }, ct);
    }
}
