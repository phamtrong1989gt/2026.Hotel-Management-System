using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần THAO TÁC HÀNG LOẠT của <see cref="ServiceTypeService"/> (R-02-09-16/18/19 — bộ chạy lô của lõi; nhật ký lô = MỘT dòng tổng kết do executor ghi, KHÔNG <c>AddLogAsync</c> trong <c>PerRow</c> — DEVIATION D6 / GAP G6 của PRD).
/// <c>BatchActionExecutor</c> nạp bản ghi qua <c>OperationalContext</c> CÓ PHẠM VI khách sạn nên Id của khách sạn khác (hoặc không còn) ra NOT_FOUND, không bao giờ bị đụng tới (H1); không cache danh mục nên không có bước làm mới cache sau lô.
/// </summary>
public partial class ServiceTypeService
{
    /// <summary>Xoá THẬT hàng loạt loại dịch vụ — dòng còn dịch vụ tham chiếu bị loại (IN_USE), dòng hợp lệ vẫn xoá (R-02-09-19).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100) + <c>ConfirmIrreversible = true</c> bắt buộc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng (thành công / thất bại kèm mã).</returns>
    /// <remarks>
    /// [Rule] Cùng luật với <see cref="Delete"/> (đối xứng — R57): <c>Validate</c> đếm <c>Service.ServiceTypeId</c> bằng MỘT truy vấn gom cho cả lô; dòng còn tham chiếu (tổng &gt; 0, kể cả dịch vụ đã ngừng) ⇒ IN_USE "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ nguyên;
    /// dòng không còn / thuộc khách sạn khác ⇒ NOT_FOUND (do executor). Đếm ở bước kiểm của executor, TRƯỚC giao dịch xoá của lô — khe hở nhỏ chấp nhận (không khoá ngoại vật lý, A-60) [AI-PROPOSED].
    /// [Side-effect] Atomic: lỗi bất ngờ ở một dòng thì cả lô rollback; MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeleteAsync(BatchActionRequest req, CancellationToken ct = default)
        => await _batchExecutor.RunAsync<ServiceType>(req,
            new BatchActionConfig<ServiceType>
            {
                ActionName = "BatchDelete",
                Atomic = true,
                Irreversible = true,
                MaxSize = MaxBatchSize,
                Validate = async (entities, ctx, c) =>
                {
                    var usage = await _serviceRepository.CountByServiceTypeAsync(entities.Select(e => e.Id).ToList(), c);   // MỘT truy vấn gom cho cả lô
                    return entities
                        .Where(e => usage.TryGetValue(e.Id, out var u) && u.Total > 0)
                        .ToDictionary(e => e.Id, e => new BatchActionFailure { Id = e.Id, Message = InUseMessage(usage[e.Id].Total), Code = "IN_USE" });
                },
                PerRow = (entity, ctx, c) =>
                {
                    _repository.Delete(entity);
                    return Task.CompletedTask;
                },
                AuditAction = "BatchDelete ServiceType"
            }, ct);

    /// <summary>Đặt Sử dụng hàng loạt — <c>Status = true</c> từng dòng, bỏ qua dòng đã Sử dụng, KHÔNG điều kiện cha (R-02-09-18).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Không cần xác nhận; non-atomic, idempotent (<c>IsAlreadyInTargetState</c>); điền UpdatedDate / UpdatedUser từ <c>ctx.Now</c> / <c>ctx.ActorId</c> (R53.O). Tầng 3 tuỳ chỉnh vì bộ đặt sẵn đòi <c>Status</c> enum (cờ bit ở đây).
    /// [Side-effect] MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default)
        => await _batchExecutor.RunAsync<ServiceType>(req,
            new BatchActionConfig<ServiceType>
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
                AuditAction = "BatchActivate ServiceType"
            }, ct);

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>Status = false</c> từng dòng, bỏ qua dòng đã Ngừng; dòng còn dịch vụ ĐANG Sử dụng bị chặn HAS_ACTIVE_CHILD (R-02-09-16).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] <c>Validate</c> đếm dịch vụ <c>Status</c> = true theo từng loại bằng MỘT truy vấn gom: dòng còn dịch vụ đang Sử dụng ⇒ HAS_ACTIVE_CHILD (nêu số), dòng khác vẫn xử lý; dòng đã Ngừng sử dụng không bị kiểm (coi là xong).
    /// Máy chủ KHÔNG ép cờ xác nhận — bước cảnh báo M6 (<see cref="CountReferencesBatch"/> + MỘT hộp chung) là của giao diện; từ chối ở M6 ⇒ giao diện KHÔNG gọi hàm này (R-02-09-17) [AI-PROPOSED]. Non-atomic, idempotent; điền UpdatedDate / UpdatedUser từ <c>ctx</c>.
    /// [Side-effect] MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default)
        => await _batchExecutor.RunAsync<ServiceType>(req,
            new BatchActionConfig<ServiceType>
            {
                ActionName = "BatchDeactivate",
                Atomic = false,
                Irreversible = false,
                MaxSize = MaxBatchSize,
                IsAlreadyInTargetState = entity => !entity.Status,
                Validate = async (entities, ctx, c) =>
                {
                    var targets = entities.Where(e => e.Status).Select(e => e.Id).ToList();   // dòng đã Ngừng sử dụng thì không cần kiểm
                    var usage = await _serviceRepository.CountByServiceTypeAsync(targets, c);   // MỘT truy vấn gom cho cả lô
                    return entities
                        .Where(e => e.Status && usage.TryGetValue(e.Id, out var u) && u.Active > 0)
                        .ToDictionary(e => e.Id, e => new BatchActionFailure { Id = e.Id, Message = ActiveChildMessage(usage[e.Id].Active), Code = "HAS_ACTIVE_CHILD" });
                },
                PerRow = (entity, ctx, c) =>
                {
                    entity.Status = false;
                    entity.UpdatedDate = ctx.Now;
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    return Task.CompletedTask;
                },
                AuditAction = "BatchDeactivate ServiceType"
            }, ct);
}
