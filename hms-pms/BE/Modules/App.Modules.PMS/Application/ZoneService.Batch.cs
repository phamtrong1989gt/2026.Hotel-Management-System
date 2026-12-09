using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần THAO TÁC HÀNG LOẠT của <see cref="ZoneService"/> (R-02-02-13/14, PRD 5.9–5.11): BatchDelete · BatchActivate · BatchDeactivate qua <see cref="IBatchActionExecutor"/> của lõi — nhật ký lô = MỘT dòng tổng kết do executor ghi (KHÔNG <c>AddLogAsync</c> trong <c>PerRow</c>; PRD 9.19 / DEVIATION D2).
/// Executor nạp dòng bằng <c>Set&lt;Zone&gt;()</c> của <c>OperationalContext</c> nên bộ lọc phạm vi khách sạn (lớp 1) làm dòng của khách sạn khác thành NOT_FOUND; ghi qua <c>_repository.Update / Delete</c> (có phạm vi, lớp 2). Không cache danh mục để làm mới (entity theo khách sạn).
/// </summary>
public partial class ZoneService
{
    /// <summary>Mã dòng lô bị chặn vì còn tầng / phòng đang Sử dụng (R-02-02-11) — dùng chung cho Validate và lần đọc lại trong PerRow.</summary>
    private const string CodeChildActive = "CHILD_ACTIVE";

    /// <summary>Xoá THẬT hàng loạt khu vực — dòng còn tầng / phòng tham chiếu bị loại (IN_USE), dòng hợp lệ vẫn xoá (R-02-02-14).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100) + <c>ConfirmIrreversible = true</c> bắt buộc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng (thành công / thất bại kèm mã).</returns>
    /// <remarks>
    /// [Rule] Cùng luật với <see cref="Delete"/> (đối xứng — R57): <c>ValidateInTransaction</c> đếm <c>Floor.ZoneId</c> + <c>Room.ZoneId</c> bằng MỘT truy vấn gom mỗi bảng cho cả lô; dòng còn tham chiếu ⇒ IN_USE "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ nguyên;
    /// dòng không còn (hoặc thuộc khách sạn khác — không thấy được) ⇒ NOT_FOUND (do executor). Đếm TRONG giao dịch xoá của lô ở mức SERIALIZABLE (A-140 C3, lessons #26): tầng / phòng chen vào giữa lúc đếm và lúc xoá phải chờ tới khi lô commit.
    /// [Side-effect] Atomic: lỗi bất ngờ ở một dòng (kể cả bế tắc) thì cả lô rollback; MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeleteAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<Zone>(req,
            new BatchActionConfig<Zone>
            {
                ActionName = "BatchDelete",
                Atomic = true,
                Irreversible = true,
                MaxSize = MaxBatchSize,
                AtomicIsolationLevel = System.Data.IsolationLevel.Serializable,
                ValidateInTransaction = async (entities, ctx, c) =>
                {
                    var (floors, rooms) = await CountChildrenAsync(entities.Select(e => e.Id).ToList(), c);   // MỘT truy vấn gom mỗi bảng cho cả lô
                    return entities
                        .Where(e => Total(floors, e.Id) + Total(rooms, e.Id) > 0)
                        .ToDictionary(e => e.Id, e => new BatchActionFailure { Id = e.Id, Message = InUseMessage(Total(floors, e.Id) + Total(rooms, e.Id)), Code = "IN_USE" });
                },
                PerRow = (entity, ctx, c) =>
                {
                    _repository.Delete(entity);
                    return Task.CompletedTask;
                },
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // deadlock ⇒ CONCURRENT_WRITE, concurrency token ⇒ ERR-STATE (review N1 / N9)
                AuditAction = "BatchDelete Zone"
            }, ct);
    }

    /// <summary>Đặt Sử dụng hàng loạt — <c>Status = true</c> từng dòng, bỏ qua dòng đã Sử dụng (R-02-02-15).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Không cần xác nhận; non-atomic, idempotent (<c>IsAlreadyInTargetState</c>); UpdatedDate = <c>CatalogEditStamp.Next(…, ctx.Now)</c> (mốc không lùi, A-145) / UpdatedUser = <c>ctx.ActorId</c> (R53.O, R-02-02-16). Tầng 3 tuỳ chỉnh vì bộ đặt sẵn đòi <c>Status</c> enum.
    /// [Side-effect] MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<Zone>(req,
            new BatchActionConfig<Zone>
            {
                ActionName = "BatchActivate",
                Atomic = false,
                Irreversible = false,
                MaxSize = MaxBatchSize,
                IsAlreadyInTargetState = entity => entity.Status,
                PerRow = (entity, ctx, c) =>
                {
                    entity.Status = true;
                    entity.UpdatedDate = CatalogEditStamp.Next(entity.UpdatedDate, entity.CreatedDate, ctx.Now);   // mốc luôn TĂNG dù đồng hồ lệch — khoá lạc quan của Sửa (A-145, khuôn A-142)
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    return Task.CompletedTask;
                },
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // deadlock ⇒ CONCURRENT_WRITE, concurrency token ⇒ ERR-STATE (review N1 / N9)
                AuditAction = "BatchActivate Zone"
            }, ct);
    }

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>Status = false</c> từng dòng, bỏ qua dòng đã Ngừng; dòng còn tầng / phòng đang Sử dụng bị chặn CHILD_ACTIVE (R-02-02-11).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Mỗi dòng áp ĐÚNG luật như <see cref="Edit"/>: <c>Validate</c> (chạy TRƯỚC bước bỏ qua dòng đã ở đúng trạng thái nên CHỈ xét dòng đang Sử dụng) đếm tầng + phòng ĐANG Sử dụng bằng MỘT truy vấn gom mỗi bảng; dòng còn ⇒ CHILD_ACTIVE nêu số tầng + số phòng,
    /// các dòng khác vẫn xử lý; PerRow đếm LẠI trong giao dịch SERIALIZABLE của từng dòng rồi mới ghi (A-145). Máy chủ KHÔNG ép cờ xác nhận — bước cảnh báo M6 (<see cref="CountReferencesBatch"/> + MỘT hộp chung) là của giao diện; từ chối ở M6 ⇒ giao diện KHÔNG gọi hàm này (R-02-02-13) [AI-PROPOSED; NEEDS CONFIRMATION: Q3].
    /// Non-atomic, idempotent; UpdatedDate = <c>CatalogEditStamp.Next(…, ctx.Now)</c>, UpdatedUser từ <c>ctx</c>. [Side-effect] MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<Zone>(req,
            new BatchActionConfig<Zone>
            {
                ActionName = "BatchDeactivate",
                Atomic = false,
                Irreversible = false,
                MaxSize = MaxBatchSize,
                Validate = async (entities, ctx, c) =>
                {
                    var activeRows = entities.Where(e => e.Status).ToList();   // dòng đã Ngừng sử dụng ⇒ coi là xong (bỏ qua ở IsAlreadyInTargetState), không chặn
                    if (activeRows.Count == 0) return new Dictionary<int, BatchActionFailure>();
                    var (floors, rooms) = await CountChildrenAsync(activeRows.Select(e => e.Id).ToList(), c);   // MỘT truy vấn gom mỗi bảng cho cả lô
                    return activeRows
                        .Where(e => Active(floors, e.Id) + Active(rooms, e.Id) > 0)
                        .ToDictionary(e => e.Id, e => new BatchActionFailure { Id = e.Id, Message = ChildActiveMessage(Active(floors, e.Id), Active(rooms, e.Id)), Code = CodeChildActive });
                },
                IsAlreadyInTargetState = entity => !entity.Status,
                // Lô không Atomic ⇒ lõi chạy PerRow NGOÀI giao dịch ⇒ PerRow TỰ bọc MỘT giao dịch SERIALIZABLE cho từng khu vực: đếm lại tầng / phòng ĐANG Sử dụng rồi ghi cùng giao dịch
                // (A-145 — đóng nợ «Ngừng hàng loạt ↔ thêm con», khuôn ServiceService.Batch / A-142). Khoá khoảng của phép đếm giữ tới commit: Thêm tầng / phòng (đọc lại Status khu vực trong Serializable)
                // chen vào giữa phải chờ hoặc bế tắc ⇒ MapFailure ⇒ CONCURRENT_WRITE; tầng / phòng đã vào trước ⇒ dòng bị loại CHILD_ACTIVE đúng như Validate.
                PerRow = (entity, ctx, c) => _transaction.ExecuteInTransactionAsync(async () =>
                {
                    var (floors, rooms) = await CountChildrenAsync([entity.Id], c);
                    var activeFloors = Active(floors, entity.Id);
                    var activeRooms = Active(rooms, entity.Id);
                    if (activeFloors + activeRooms > 0)
                        throw new BatchRowException(ChildActiveMessage(activeFloors, activeRooms), CodeChildActive);
                    entity.Status = false;
                    entity.UpdatedDate = CatalogEditStamp.Next(entity.UpdatedDate, entity.CreatedDate, ctx.Now);   // mốc luôn TĂNG dù đồng hồ lệch — khoá lạc quan của Sửa (A-145)
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    await _repository.SaveChangesAsync(c);
                }, System.Data.IsolationLevel.Serializable, c),
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // deadlock ⇒ CONCURRENT_WRITE, concurrency token ⇒ ERR-STATE (review N1 / N9)
                AuditAction = "BatchDeactivate Zone"
            }, ct);
    }
}
