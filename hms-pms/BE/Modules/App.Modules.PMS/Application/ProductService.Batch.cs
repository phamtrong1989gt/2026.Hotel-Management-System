using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Thao tác HÀNG LOẠT của <see cref="ProductService"/> (R-02-11-27) — mỗi dòng áp luật của thao tác đơn; phạm vi khách sạn do bộ lọc truy vấn trung tâm của context (Id khách sạn khác ⇒ «Dữ liệu không tồn tại» ở dòng đó).
/// </summary>
public partial class ProductService
{
    private const string CodeInUse = "IN_USE";
    private const string CodeServiceRequired = "SERVICE_REQUIRED";
    private const string CodeServiceInvalid = "SERVICE_INVALID";

    /// <inheritdoc />
    public async Task<APIResponse<BatchActionResult>> BatchDeleteAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        Dictionary<int, List<ProductsService>> links = [];   // liên kết dịch vụ của CẢ LÔ — nạp MỘT lần ở Validate (một truy vấn), PerRow chỉ tra
        return await _batchExecutor.RunAsync<Product>(req,
            new BatchActionConfig<Product>
            {
                ActionName = "BatchDelete",
                Atomic = true,
                Irreversible = true,
                MaxSize = MaxBatchSize,
                Validate = async (entities, ctx, c) =>
                {
                    var ids = entities.Select(e => e.Id).ToList();
                    var counts = await CountAllReferencesAsync(ids, c);   // MỘT truy vấn gom mỗi bảng cho cả lô
                    links = (await _linkRepository.SearchAsync(asNoTracking: false, x => ids.Contains(x.ProductId), cancellationToken: c))
                        .GroupBy(x => x.ProductId).ToDictionary(g => g.Key, g => g.ToList());
                    return entities.Where(e => counts.Total(e.Id) > 0)
                        .ToDictionary(e => e.Id, e => new BatchActionFailure { Id = e.Id, Message = InUseMessage(counts.Total(e.Id)), Code = CodeInUse });
                },
                PerRow = (entity, ctx, c) =>
                {
                    foreach (var link in links.GetValueOrDefault(entity.Id) ?? [])
                        _linkRepository.Delete(link);
                    _repository.Delete(entity);
                    return Task.CompletedTask;
                },
                AuditAction = "BatchDelete Product"
            }, ct);
    }

    /// <inheritdoc />
    public async Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<Product>(req,
            new BatchActionConfig<Product>
            {
                ActionName = "BatchActivate",
                Atomic = false,
                Irreversible = false,
                MaxSize = MaxBatchSize,
                Validate = async (entities, ctx, c) =>
                {
                    var failures = new Dictionary<int, BatchActionFailure>();
                    var inactive = entities.Where(e => !e.Status).ToList();   // dòng đã Sử dụng ⇒ coi là xong (bỏ qua ở IsAlreadyInTargetState), không chặn
                    if (inactive.Count == 0) return failures;

                    // [Guard] Đặt Sử dụng là một lần Lưu ⇒ cùng luật liên kết dịch vụ của thao tác đơn (R-02-11-12 / 27; PRD §9.9).
                    var ids = inactive.Select(e => e.Id).ToList();
                    var byProduct = (await _linkRepository.GetAllAsync(x => ids.Contains(x.ProductId), c)).ToLookup(x => x.ProductId, x => x.ServiceId);
                    var serviceIds = byProduct.SelectMany(g => g).Distinct().ToList();
                    Dictionary<int, Service> services = serviceIds.Count == 0
                        ? []
                        : (await _serviceRepository.GetAllAsync(x => serviceIds.Contains(x.Id), c)).ToDictionary(x => x.Id);
                    foreach (var entity in inactive)
                    {
                        var linked = byProduct[entity.Id].ToList();
                        if (linked.Count == 0)
                        {
                            failures[entity.Id] = new BatchActionFailure { Id = entity.Id, Message = MSG_SERVICE_REQUIRED, Code = CodeServiceRequired };
                            continue;
                        }
                        var invalid = linked
                            .Where(id => !services.TryGetValue(id, out var s) || !s.Status || s.BillType != EBillType.BillItems)
                            .Select(id => services.TryGetValue(id, out var s) ? s.Code : $"#{id}")
                            .ToList();
                        if (invalid.Count > 0)
                            failures[entity.Id] = new BatchActionFailure { Id = entity.Id, Message = ServiceInvalidMessage(string.Join(", ", invalid)), Code = CodeServiceInvalid };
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
                AuditAction = "BatchActivate Product"
            }, ct);
    }

    /// <inheritdoc />
    public async Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<Product>(req,
            new BatchActionConfig<Product>
            {
                ActionName = "BatchDeactivate",
                Atomic = false,
                Irreversible = false,
                MaxSize = MaxBatchSize,
                IsAlreadyInTargetState = entity => !entity.Status,
                PerRow = (entity, ctx, c) =>
                {
                    // Còn tham chiếu vẫn được ngừng — cảnh báo là bước của giao diện (R-02-11-20).
                    entity.Status = false;
                    entity.UpdatedDate = ctx.Now;
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    return Task.CompletedTask;
                },
                AuditAction = "BatchDeactivate Product"
            }, ct);
    }
}
