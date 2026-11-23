using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần THAO TÁC HÀNG LOẠT của <see cref="TaxAndServiceChargeService"/> (R-02-13-8/10): BatchDelete · BatchActivate · BatchDeactivate qua <see cref="IBatchActionExecutor"/> của lõi — nhật ký lô = MỘT dòng tổng kết do executor ghi (KHÔNG <c>AddLogAsync</c> trong <c>PerRow</c>).
/// Executor nạp dòng bằng <c>Set&lt;TaxAndServiceCharge&gt;()</c> của <c>OperationalContext</c> nên bộ lọc phạm vi khách sạn (lớp 1) làm dòng của khách sạn khác thành NOT_FOUND; ghi qua <c>_repository.Update / Delete</c> (có phạm vi, lớp 2).
/// KHÔNG đếm tham chiếu (luôn 0 — R-02-13-8): hộp xác nhận hàng loạt theo số tham chiếu KHÔNG tồn tại.
/// </summary>
public partial class TaxAndServiceChargeService
{
    /// <summary>Xoá THẬT hàng loạt mức thuế phí — dòng là mức mặc định của khách sạn bị loại (DEFAULT_LEVEL_LOCKED), dòng hợp lệ vẫn xoá (R-02-13-10).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100) + <c>ConfirmIrreversible = true</c> bắt buộc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng (thành công / thất bại kèm mã).</returns>
    /// <remarks>
    /// [Rule] Cùng luật với <see cref="Delete"/> (đối xứng — R57): <c>Validate</c> đọc Hotel MỘT lần cho cả lô, dòng là mức mặc định ⇒ DEFAULT_LEVEL_LOCKED (giữ nguyên); dòng không còn (hoặc thuộc khách sạn khác — không thấy được) ⇒ NOT_FOUND (do executor).
    /// [Side-effect] Atomic: lỗi bất ngờ ở một dòng thì cả lô rollback; MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeleteAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<TaxAndServiceCharge>(req,
            new BatchActionConfig<TaxAndServiceCharge>
            {
                ActionName = "BatchDelete",
                Atomic = true,
                Irreversible = true,
                MaxSize = MaxBatchSize,
                Validate = async (entities, ctx, c) => await DefaultLevelFailuresAsync(entities, c),
                PerRow = (entity, ctx, c) =>
                {
                    _repository.Delete(entity);
                    return Task.CompletedTask;
                },
                AuditAction = "BatchDelete TaxAndServiceCharge"
            }, ct);
    }

    /// <summary>Đặt Sử dụng hàng loạt — <c>Status = true</c> từng dòng, bỏ qua dòng đã Sử dụng (R-02-13-9).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Không cần xác nhận; non-atomic, idempotent (<c>IsAlreadyInTargetState</c>); điền UpdatedDate / UpdatedUser từ <c>ctx.Now</c> / <c>ctx.ActorId</c> (R53.O, R-02-13-13). Tầng 3 tuỳ chỉnh vì bộ đặt sẵn đòi <c>Status</c> enum.
    /// [Side-effect] MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<TaxAndServiceCharge>(req,
            new BatchActionConfig<TaxAndServiceCharge>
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
                AuditAction = "BatchActivate TaxAndServiceCharge"
            }, ct);
    }

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>Status = false</c> từng dòng, bỏ qua dòng đã Ngừng; dòng là mức mặc định của khách sạn bị chặn DEFAULT_LEVEL_LOCKED (R-02-13-10).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Mỗi dòng áp ĐÚNG luật như <see cref="Edit"/>: <c>Validate</c> (chạy TRƯỚC bước bỏ qua dòng đã ở đúng trạng thái nên CHỈ xét dòng đang Sử dụng) đọc Hotel MỘT lần cho cả lô; dòng là mức mặc định ⇒ DEFAULT_LEVEL_LOCKED, các dòng khác vẫn xử lý.
    /// KHÔNG hộp xác nhận theo số tham chiếu (luôn 0). Non-atomic, idempotent; điền UpdatedDate / UpdatedUser từ <c>ctx</c>. [Side-effect] MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<TaxAndServiceCharge>(req,
            new BatchActionConfig<TaxAndServiceCharge>
            {
                ActionName = "BatchDeactivate",
                Atomic = false,
                Irreversible = false,
                MaxSize = MaxBatchSize,
                Validate = async (entities, ctx, c) => await DefaultLevelFailuresAsync(entities.Where(e => e.Status).ToList(), c),   // dòng đã Ngừng sử dụng ⇒ coi là xong (bỏ qua ở IsAlreadyInTargetState), không chặn
                IsAlreadyInTargetState = entity => !entity.Status,
                PerRow = (entity, ctx, c) =>
                {
                    entity.Status = false;
                    entity.UpdatedDate = ctx.Now;
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    return Task.CompletedTask;
                },
                AuditAction = "BatchDeactivate TaxAndServiceCharge"
            }, ct);
    }
}
