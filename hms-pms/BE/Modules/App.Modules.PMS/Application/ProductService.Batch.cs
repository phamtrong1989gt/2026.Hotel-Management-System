using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Thao tác HÀNG LOẠT của <see cref="ProductService"/> (R-02-11-27) — mỗi dòng áp luật của thao tác đơn; phạm vi khách sạn do bộ lọc truy vấn trung tâm của context (Id khách sạn khác ⇒ «Dữ liệu không tồn tại» ở dòng đó).
/// <para>Ghi tranh chấp (A-140 C2 / C3 + A-141; dev chốt theo đề xuất reviewer 2026-12-03 — A-142): cả 3 lô khai <c>MapFailure = HotelCatalogWriteErrors.MapBatchFailure</c> (bế tắc ⇒ CONCURRENT_WRITE, concurrency token ⇒ ERR-STATE);
/// lô bật / tắt đặt mốc bằng <c>CatalogEditStamp.Next(…, ctx.Now)</c>; Xoá lô đếm tham chiếu TRONG giao dịch lô SERIALIZABLE (<c>ValidateInTransaction</c>).</para>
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
                AtomicIsolationLevel = System.Data.IsolationLevel.Serializable,
                // Đếm TRONG giao dịch xoá của lô ở mức SERIALIZABLE (A-140 C3, lessons #26): tham chiếu chen vào giữa lúc đếm và lúc xoá phải chờ tới khi lô commit (đối xứng Delete đơn — R57).
                ValidateInTransaction = async (entities, ctx, c) =>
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
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // deadlock ⇒ CONCURRENT_WRITE, concurrency token ⇒ ERR-STATE (A-142)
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

                    // [Guard] Đặt Sử dụng là một lần Lưu ⇒ cùng luật liên kết dịch vụ của thao tác đơn (R-02-11-12 / 27; PRD §9.9). MỘT truy vấn gom mỗi bảng cho cả lô.
                    return await LinkedServiceFailuresAsync(inactive.Select(e => e.Id).ToList(), c);
                },
                IsAlreadyInTargetState = entity => entity.Status,
                // Lô không Atomic ⇒ lõi chạy PerRow NGOÀI giao dịch ⇒ PerRow TỰ bọc MỘT giao dịch SERIALIZABLE cho từng sản phẩm: đọc lại liên kết + dịch vụ cha rồi ghi cùng giao dịch (dev chốt Q2 theo đề xuất reviewer 2026-12-03, A-142; khuôn lô Đổi loại phòng — A-141).
                // Dịch vụ bị ngừng / đổi cách ghi bill / gỡ liên kết chen vào giữa Validate và lúc ghi ⇒ dòng bị loại đúng mã của Validate; bế tắc ⇒ MapFailure ⇒ CONCURRENT_WRITE.
                PerRow = (entity, ctx, c) => _transaction.ExecuteInTransactionAsync(async () =>
                {
                    if ((await LinkedServiceFailuresAsync([entity.Id], c)).GetValueOrDefault(entity.Id) is { } failure)
                        throw new BatchRowException(failure.Message, failure.Code);
                    entity.Status = true;
                    entity.UpdatedDate = CatalogEditStamp.Next(entity.UpdatedDate, entity.CreatedDate, ctx.Now);   // mốc luôn TĂNG dù đồng hồ lệch (khoá lạc quan của Sửa)
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    await _repository.SaveChangesAsync(c);
                }, System.Data.IsolationLevel.Serializable, c),
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // deadlock ⇒ CONCURRENT_WRITE, concurrency token ⇒ ERR-STATE (A-142)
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
                    entity.UpdatedDate = CatalogEditStamp.Next(entity.UpdatedDate, entity.CreatedDate, ctx.Now);   // mốc luôn TĂNG dù đồng hồ lệch (khoá lạc quan của Sửa)
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    return Task.CompletedTask;
                },
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // deadlock ⇒ CONCURRENT_WRITE, concurrency token ⇒ ERR-STATE (A-142)
                AuditAction = "BatchDeactivate Product"
            }, ct);
    }

    /// <summary>
    /// Hàm làm gì: luật liên kết dịch vụ của lần «Đặt Sử dụng» (R-02-11-12 / 27): sản phẩm không còn liên kết ⇒ SERVICE_REQUIRED; có dịch vụ không còn / Ngừng sử dụng / không ghi bill theo sản phẩm ⇒ SERVICE_INVALID nêu mã.
    /// Tham số: <paramref name="productIds"/> — Id sản phẩm cần kiểm; <paramref name="ct"/> — token huỷ. Trả về: lỗi theo Id (Id không có trong dict = hợp lệ). Tác dụng phụ: hai truy vấn gom (liên kết, dịch vụ) — dùng cả ở Validate (cả lô) và trong giao dịch PerRow (một dòng).
    /// </summary>
    /// <param name="productIds">Id sản phẩm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Lỗi theo Id sản phẩm.</returns>
    private async Task<Dictionary<int, BatchActionFailure>> LinkedServiceFailuresAsync(IReadOnlyCollection<int> productIds, CancellationToken ct)
    {
        var failures = new Dictionary<int, BatchActionFailure>();
        var byProduct = (await _linkRepository.GetAllAsync(x => productIds.Contains(x.ProductId), ct)).ToLookup(x => x.ProductId, x => x.ServiceId);
        var serviceIds = byProduct.SelectMany(g => g).Distinct().ToList();
        Dictionary<int, Service> services = serviceIds.Count == 0
            ? []
            : (await _serviceRepository.GetAllAsync(x => serviceIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        foreach (var id in productIds)
        {
            var linked = byProduct[id].ToList();
            if (linked.Count == 0)
            {
                failures[id] = new BatchActionFailure { Id = id, Message = MSG_SERVICE_REQUIRED, Code = CodeServiceRequired };
                continue;
            }
            var invalid = linked
                .Where(serviceId => !services.TryGetValue(serviceId, out var s) || !s.Status || s.BillType != EBillType.BillItems)
                .Select(serviceId => services.TryGetValue(serviceId, out var s) ? s.Code : $"#{serviceId}")
                .ToList();
            if (invalid.Count > 0)
                failures[id] = new BatchActionFailure { Id = id, Message = ServiceInvalidMessage(string.Join(", ", invalid)), Code = CodeServiceInvalid };
        }
        return failures;
    }
}
