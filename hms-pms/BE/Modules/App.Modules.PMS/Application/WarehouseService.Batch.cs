using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần THAO TÁC HÀNG LOẠT của <see cref="WarehouseService"/> (R-02-16-8/11/13/14, PRD 5.9–5.11): BatchDelete · BatchActivate · BatchDeactivate qua <see cref="IBatchActionExecutor"/> của lõi — nhật ký lô = MỘT dòng tổng kết do executor ghi (KHÔNG <c>AddLogAsync</c> trong <c>PerRow</c>; PRD 9.18 / DEVIATION D7).
/// Executor nạp dòng bằng <c>Set&lt;Warehouse&gt;()</c> của <c>OperationalContext</c> nên bộ lọc phạm vi khách sạn (lớp 1) làm dòng của khách sạn khác thành NOT_FOUND; ghi qua <c>_repository.Update / Delete</c> (có phạm vi, lớp 2). Không cache danh mục để làm mới (entity theo khách sạn).
/// Mỗi dòng được xử lý ĐỘC LẬP: dòng bị chặn (Kho chính, kho xuất của dịch vụ đang Sử dụng, còn tham chiếu) nằm ở danh sách lỗi, các dòng khác vẫn chạy (PRD 9.17).
/// <para>Ghi tranh chấp (A-145, khuôn Service A-142 / A-143): cả 3 lô khai <c>MapFailure = HotelCatalogWriteErrors.MapBatchFailure</c> (bế tắc 1205 ⇒ CONCURRENT_WRITE, concurrency token ⇒ ERR-STATE);
/// lô bật / tắt đặt mốc bằng <c>CatalogEditStamp.Next(…, ctx.Now)</c> (mốc KHÔNG lùi); Đặt Ngừng sử dụng đếm lại dịch vụ đang dùng kho trong giao dịch SERIALIZABLE của TỪNG dòng (PRD 9.19).</para>
/// </summary>
public partial class WarehouseService
{
    /// <summary>Mã lỗi dòng của lô Đặt Ngừng sử dụng khi kho là kho xuất của dịch vụ đang Sử dụng (R-02-16-11b) — dùng chung cho <c>Validate</c> và lần đếm lại trong <c>PerRow</c>.</summary>
    private const string CodeUsedByActiveService = "USED_BY_ACTIVE_SERVICE";

    /// <summary>Xoá THẬT hàng loạt kho — Kho chính bị loại (MAIN_WAREHOUSE_NO_DELETE), dòng còn tham chiếu bị loại (IN_USE), dòng hợp lệ vẫn xoá (R-02-16-8, R-02-16-14).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100) + <c>ConfirmIrreversible = true</c> bắt buộc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng (thành công / thất bại kèm mã).</returns>
    /// <remarks>
    /// [Rule] Cùng luật với <see cref="Delete"/> (đối xứng — R57): <c>ValidateInTransaction</c> chặn Kho chính trước, rồi đếm năm bảng bằng MỘT truy vấn gom mỗi bảng cho cả lô (<c>StockTransfer</c> hai cột kho); dòng còn tham chiếu ⇒ IN_USE "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ nguyên;
    /// dòng không còn (hoặc thuộc khách sạn khác — không thấy được) ⇒ NOT_FOUND (do executor). Đếm TRONG giao dịch xoá của lô (lõi chạy SERIALIZABLE khi khai <c>ValidateInTransaction</c>) nên tham chiếu chen vào giữa lúc kiểm và lúc xoá
    /// không làm mất kho (A-140 C3, lessons #26, PRD 9.19); hai lô tranh chấp có thể bế tắc ⇒ cả lô rollback, người dùng thực hiện lại.
    /// [Side-effect] Atomic: lỗi bất ngờ ở một dòng thì cả lô rollback; MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeleteAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<Warehouse>(req,
            new BatchActionConfig<Warehouse>
            {
                ActionName = "BatchDelete",
                Atomic = true,
                Irreversible = true,
                MaxSize = MaxBatchSize,
                AtomicIsolationLevel = System.Data.IsolationLevel.Serializable,   // tường minh (lõi cũng mặc định Serializable khi có ValidateInTransaction) — A-140 C3
                ValidateInTransaction = async (entities, ctx, c) =>
                {
                    var failures = new Dictionary<int, BatchActionFailure>();
                    foreach (var main in entities.Where(e => IsMainCode(e.Code)))
                        failures[main.Id] = new BatchActionFailure { Id = main.Id, Message = MSG_MAIN_NO_DELETE, Code = "MAIN_WAREHOUSE_NO_DELETE" };

                    var rest = entities.Where(e => !failures.ContainsKey(e.Id)).Select(e => e.Id).ToList();
                    if (rest.Count == 0) return failures;

                    var counts = await CountAllReferencesAsync(rest, 0, c);   // MỘT truy vấn gom mỗi bảng cho cả lô
                    foreach (var id in rest.Where(id => counts.Total(id) > 0))
                        failures[id] = new BatchActionFailure { Id = id, Message = InUseMessage(counts.Total(id)), Code = "IN_USE" };
                    return failures;
                },
                PerRow = (entity, ctx, c) =>
                {
                    _repository.Delete(entity);
                    return Task.CompletedTask;
                },
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // deadlock ⇒ CONCURRENT_WRITE, concurrency token ⇒ ERR-STATE (A-145)
                AuditAction = "BatchDelete Warehouse"
            }, ct);
    }

    /// <summary>Đặt Sử dụng hàng loạt — <c>IsActive = true</c> từng dòng, bỏ qua dòng đã Sử dụng (R-02-16-13).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Không cần xác nhận; non-atomic, idempotent (<c>IsAlreadyInTargetState</c> — Kho chính luôn Sử dụng nên được bỏ qua); UpdatedDate = <c>CatalogEditStamp.Next(…, ctx.Now)</c> (mốc luôn TĂNG dù đồng hồ lệch — A-145), UpdatedUser = <c>ctx.ActorId</c> (R53.O, R-02-16-17).
    /// Tầng 3 tuỳ chỉnh vì bộ đặt sẵn đòi cột <c>Status</c> enum mà cột của module là <c>IsActive</c> bool (GAP G2). [Side-effect] MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<Warehouse>(req,
            new BatchActionConfig<Warehouse>
            {
                ActionName = "BatchActivate",
                Atomic = false,
                Irreversible = false,
                MaxSize = MaxBatchSize,
                IsAlreadyInTargetState = entity => entity.IsActive,
                PerRow = (entity, ctx, c) =>
                {
                    entity.IsActive = true;
                    entity.UpdatedDate = CatalogEditStamp.Next(entity.UpdatedDate, entity.CreatedDate, ctx.Now);   // mốc luôn TĂNG dù đồng hồ lệch (khoá lạc quan của Sửa)
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    return Task.CompletedTask;
                },
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // deadlock ⇒ CONCURRENT_WRITE, concurrency token ⇒ ERR-STATE (A-145)
                AuditAction = "BatchActivate Warehouse"
            }, ct);
    }

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>IsActive = false</c> từng dòng, bỏ qua dòng đã Ngừng; dòng Kho chính hoặc là kho xuất của dịch vụ đang Sử dụng bị chặn (R-02-16-8, R-02-16-11).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Mỗi dòng áp ĐÚNG luật như <see cref="Edit"/>: <c>Validate</c> (chạy TRƯỚC bước bỏ qua dòng đã ở đúng trạng thái nên CHỈ xét dòng đang Sử dụng) chặn Kho chính ⇒ MAIN_WAREHOUSE_NO_DEACTIVATE (không đếm); các dòng còn lại đếm dịch vụ ĐANG Sử dụng dùng làm kho xuất bằng MỘT truy vấn gom cho cả lô;
    /// dòng có ⇒ USED_BY_ACTIVE_SERVICE nêu ≤ 10 mã, các dòng khác vẫn xử lý. Máy chủ KHÔNG ép cờ xác nhận — bước cảnh báo M6 (<see cref="CountReferencesBatch"/> + MỘT hộp chung) là của giao diện; từ chối ở M6 ⇒ giao diện KHÔNG gọi hàm này (R-02-16-12) [AI-PROPOSED; NEEDS CONFIRMATION: Q2].
    /// Lô không Atomic ⇒ lõi chạy <c>PerRow</c> NGOÀI giao dịch ⇒ <c>PerRow</c> TỰ bọc MỘT giao dịch SERIALIZABLE cho từng kho: ĐẾM LẠI dịch vụ đang Sử dụng dùng kho làm kho xuất rồi ghi cùng giao dịch (A-145, khuôn Service A-143(5); PRD 9.19) —
    /// dịch vụ được bật / trỏ vào kho chen giữa <c>Validate</c> và lúc ghi ⇒ dòng bị loại USED_BY_ACTIVE_SERVICE (<see cref="BatchRowException"/>); bế tắc ⇒ <c>MapFailure</c> ⇒ CONCURRENT_WRITE.
    /// Non-atomic, idempotent; UpdatedDate = <c>CatalogEditStamp.Next(…, ctx.Now)</c>, UpdatedUser = <c>ctx.ActorId</c>. [Side-effect] MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<Warehouse>(req,
            new BatchActionConfig<Warehouse>
            {
                ActionName = "BatchDeactivate",
                Atomic = false,
                Irreversible = false,
                MaxSize = MaxBatchSize,
                Validate = async (entities, ctx, c) =>
                {
                    var failures = new Dictionary<int, BatchActionFailure>();
                    var activeRows = entities.Where(e => e.IsActive).ToList();   // dòng đã Ngừng sử dụng ⇒ coi là xong (bỏ qua ở IsAlreadyInTargetState), không chặn
                    foreach (var main in activeRows.Where(e => IsMainCode(e.Code)))
                        failures[main.Id] = new BatchActionFailure { Id = main.Id, Message = MSG_MAIN_NO_DEACTIVATE, Code = "MAIN_WAREHOUSE_NO_DEACTIVATE" };

                    var rest = activeRows.Where(e => !failures.ContainsKey(e.Id)).Select(e => e.Id).ToList();
                    if (rest.Count == 0) return failures;

                    var usage = await _serviceRepository.CountByWarehouseAsync(rest, MaxServiceCodesShown, c);   // MỘT GROUP BY cho cả lô (+ mã cho dòng có dịch vụ đang dùng)
                    foreach (var id in rest.Where(id => usage.TryGetValue(id, out var u) && u.Active > 0))
                        failures[id] = new BatchActionFailure { Id = id, Message = UsedByActiveServiceMessage(usage[id].Active, usage[id].ActiveCodes), Code = CodeUsedByActiveService };
                    return failures;
                },
                IsAlreadyInTargetState = entity => !entity.IsActive,
                PerRow = (entity, ctx, c) => _transaction.ExecuteInTransactionAsync(async () =>
                {
                    var usage = (await _serviceRepository.CountByWarehouseAsync([entity.Id], MaxServiceCodesShown, c)).GetValueOrDefault(entity.Id);
                    if (usage is { Active: > 0 })
                        throw new BatchRowException(UsedByActiveServiceMessage(usage.Active, usage.ActiveCodes), CodeUsedByActiveService);
                    entity.IsActive = false;
                    entity.UpdatedDate = CatalogEditStamp.Next(entity.UpdatedDate, entity.CreatedDate, ctx.Now);   // mốc luôn TĂNG dù đồng hồ lệch (khoá lạc quan của Sửa)
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    await _repository.SaveChangesAsync(c);
                }, System.Data.IsolationLevel.Serializable, c),
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // deadlock ⇒ CONCURRENT_WRITE, concurrency token ⇒ ERR-STATE (A-145)
                AuditAction = "BatchDeactivate Warehouse"
            }, ct);
    }
}
