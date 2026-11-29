using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần THAO TÁC HÀNG LOẠT của <see cref="PartnerService"/> (R-03-02-35): BatchDelete · BatchActivate · BatchDeactivate qua <see cref="IBatchActionExecutor"/> — nhật ký lô = MỘT dòng tổng kết của executor (KHÔNG <c>AddLogAsync</c> trong <c>PerRow</c>).
/// Executor nạp dòng qua <c>OperationalContext</c> có bộ lọc phạm vi nên dòng khách sạn khác thành NOT_FOUND; ghi qua <c>_repository.Update / Delete</c> (có phạm vi). Mỗi dòng áp đúng luật của thao tác đơn.
/// </summary>
public partial class PartnerService
{
    /// <summary>Mã lỗi dòng của đối tác mặc định (R-03-02-24).</summary>
    private const string CodeDefaultProtected = "DEFAULT_PROTECTED";

    /// <summary>Xoá THẬT hàng loạt — đối tác mặc định bị loại (DEFAULT_PROTECTED), dòng còn tham chiếu bị loại (IN_USE), dòng hợp lệ vẫn xoá.</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100) + <c>ConfirmIrreversible = true</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>[Rule] Đối xứng với <see cref="Delete"/> (R57): <c>Validate</c> đếm tham chiếu bằng một truy vấn gom mỗi bảng cho cả lô; đếm TRƯỚC giao dịch xoá của lô — khe hở nhỏ chấp nhận [AI-PROPOSED]. [Side-effect] Atomic; một dòng nhật ký tổng kết.</remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeleteAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<Partner>(req,
            new BatchActionConfig<Partner>
            {
                ActionName = "BatchDelete",
                Atomic = true,
                Irreversible = true,
                MaxSize = MaxBatchSize,
                Validate = async (entities, ctx, c) =>
                {
                    var counts = await CountReferencesAsync(entities.Select(e => e.Id).ToList(), c);
                    var failures = new Dictionary<int, BatchActionFailure>();
                    foreach (var entity in entities)
                    {
                        if (entity.IsDefault)
                            failures[entity.Id] = new BatchActionFailure { Id = entity.Id, Message = PartnerRules.DefaultCannotDeleteMessage, Code = CodeDefaultProtected };
                        else if (counts.Total(entity.Id) > 0)
                            failures[entity.Id] = new BatchActionFailure { Id = entity.Id, Message = PartnerRules.InUseMessage(counts.Total(entity.Id)), Code = "IN_USE" };
                    }
                    return failures;
                },
                PerRow = (entity, ctx, c) =>
                {
                    _repository.Delete(entity);
                    return Task.CompletedTask;
                },
                AuditAction = "BatchDelete Partner"
            }, ct);
    }

    /// <summary>Đặt Sử dụng hàng loạt — <c>Status = true</c> từng dòng, bỏ qua dòng đã Sử dụng.</summary>
    /// <param name="req">Thân lô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>[Rule] Non-atomic, idempotent; điền UpdatedDate / UpdatedUser từ <c>ctx</c> (R53.O). [Side-effect] Một dòng nhật ký tổng kết.</remarks>
    public async Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<Partner>(req,
            new BatchActionConfig<Partner>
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
                AuditAction = "BatchActivate Partner"
            }, ct);
    }

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>Status = false</c> từng dòng; đối tác mặc định bị loại (DEFAULT_PROTECTED — R-03-02-24).</summary>
    /// <param name="req">Thân lô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>[Rule] Không đếm tham chiếu (đối tác Ngừng vẫn hiện ở đơn cũ — R-03-02-19). Non-atomic, idempotent. [Side-effect] Một dòng nhật ký tổng kết.</remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<Partner>(req,
            new BatchActionConfig<Partner>
            {
                ActionName = "BatchDeactivate",
                Atomic = false,
                Irreversible = false,
                MaxSize = MaxBatchSize,
                IsAlreadyInTargetState = entity => !entity.Status,
                Validate = (entities, ctx, c) => Task.FromResult(entities
                    .Where(e => e.IsDefault)
                    .ToDictionary(e => e.Id, e => new BatchActionFailure { Id = e.Id, Message = PartnerRules.DefaultCannotDeactivateMessage, Code = CodeDefaultProtected })),
                PerRow = (entity, ctx, c) =>
                {
                    entity.Status = false;
                    entity.UpdatedDate = ctx.Now;
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    return Task.CompletedTask;
                },
                AuditAction = "BatchDeactivate Partner"
            }, ct);
    }
}
