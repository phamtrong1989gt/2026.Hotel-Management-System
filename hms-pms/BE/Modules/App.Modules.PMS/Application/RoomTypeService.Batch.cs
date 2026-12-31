using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần THAO TÁC HÀNG LOẠT của <see cref="RoomTypeService"/> (R-02-04-11/12/13, PRD 5.9–5.11): BatchDelete · BatchActivate · BatchDeactivate qua <see cref="IBatchActionExecutor"/> của lõi — nhật ký lô = MỘT dòng tổng kết do executor ghi (KHÔNG <c>AddLogAsync</c> trong <c>PerRow</c>; điều phối chốt 2026-11-22 / DEVIATION D2).
/// Executor nạp dòng bằng <c>Set&lt;RoomType&gt;()</c> của <c>OperationalContext</c> nên bộ lọc phạm vi khách sạn (lớp 1) làm dòng của khách sạn khác thành NOT_FOUND; ghi qua <c>_repository.Update / Delete</c> (có phạm vi, lớp 2). Không cache danh mục để làm mới (entity theo khách sạn).
/// </summary>
public partial class RoomTypeService
{
    /// <summary>Xoá THẬT hàng loạt loại phòng — dòng còn tham chiếu ở 8 cột bị loại (IN_USE), dòng hợp lệ vẫn xoá (R-02-04-13).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100) + <c>ConfirmIrreversible = true</c> bắt buộc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng (thành công / thất bại kèm mã).</returns>
    /// <remarks>
    /// [Rule] Cùng luật với <see cref="Delete"/> (đối xứng — R57): <c>ValidateInTransaction</c> đếm 8 cột bằng 8 truy vấn đếm gom cho cả lô (MỘT mỗi bảng, <c>RoomMoveHistory</c> 2); dòng còn tham chiếu ⇒ IN_USE "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ nguyên;
    /// dòng không còn (hoặc thuộc khách sạn khác — không thấy được) ⇒ NOT_FOUND (do executor). Đếm TRONG giao dịch xoá của lô ở mức SERIALIZABLE (A-140 C3, lessons #26): bản ghi tham chiếu chen vào giữa lúc đếm và lúc xoá phải chờ tới khi lô commit.
    /// [Side-effect] Atomic: lỗi bất ngờ ở một dòng (kể cả bế tắc) thì cả lô rollback; MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeleteAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<RoomType>(req,
            new BatchActionConfig<RoomType>
            {
                ActionName = "BatchDelete",
                Atomic = true,
                Irreversible = true,
                MaxSize = MaxBatchSize,
                AtomicIsolationLevel = System.Data.IsolationLevel.Serializable,
                ValidateInTransaction = async (entities, ctx, c) =>
                {
                    var counts = await CountAllReferencesAsync(entities.Select(e => e.Id).ToList(), c);   // 8 truy vấn đếm gom cho cả lô (MỘT mỗi bảng, RoomMoveHistory 2)
                    return entities
                        .Where(e => counts.Total(e.Id) > 0)
                        .ToDictionary(e => e.Id, e => new BatchActionFailure { Id = e.Id, Message = InUseMessage(counts.Total(e.Id)), Code = "IN_USE" });
                },
                PerRow = (entity, ctx, c) =>
                {
                    _repository.Delete(entity);
                    return Task.CompletedTask;
                },
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // deadlock ⇒ CONCURRENT_WRITE, concurrency token ⇒ ERR-STATE (review N1 / N9)
                AuditAction = "BatchDelete RoomType"
            }, ct);
    }

    /// <summary>Đặt Sử dụng hàng loạt — <c>Status = true</c> từng dòng, bỏ qua dòng đã Sử dụng (R-02-04-14).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Không cần xác nhận; non-atomic, idempotent (<c>IsAlreadyInTargetState</c>); điền UpdatedDate / UpdatedUser từ <c>ctx.Now</c> / <c>ctx.ActorId</c> (R53.O, R-02-04-15). Tầng 3 tuỳ chỉnh vì bộ đặt sẵn đòi <c>Status</c> enum.
    /// [Side-effect] MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        var result = await _batchExecutor.RunAsync<RoomType>(req,
            new BatchActionConfig<RoomType>
            {
                ActionName = "BatchActivate",
                Atomic = false,
                Irreversible = false,
                MaxSize = MaxBatchSize,
                IsAlreadyInTargetState = entity => entity.Status,
                PerRow = (entity, ctx, c) =>
                {
                    entity.Status = true;
                    entity.UpdatedDate = CatalogEditStamp.Next(entity.UpdatedDate, entity.CreatedDate, ctx.Now);   // mốc luôn tăng dù đồng hồ lệch (khoá lạc quan, review RoomType 2026-12-02)
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    return Task.CompletedTask;
                },
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // deadlock ⇒ CONCURRENT_WRITE, concurrency token ⇒ ERR-STATE (review N1 / N9)
                AuditAction = "BatchActivate RoomType"
            }, ct);
        // Đổi trạng thái loại phòng đã ghép đổi số đẩy lên kênh (R-16-04-2); dòng bị chặn xếp thừa cũng vô hại.
        await _channelStock.EnqueueRoomTypesAsync([.. req.SelectedIds], ct);
        return result;
    }

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>Status = false</c> từng dòng, bỏ qua dòng đã Ngừng; dòng còn phòng đang Sử dụng bị chặn CHILD_ACTIVE, dòng còn phòng-đơn Booked / Checkin bị chặn STAY_ACTIVE (R-02-04-11; đề bài «tồn phòng» 2026-12-26: khoá tồn trong giao dịch từng dòng, chờ quá hạn ⇒ dòng ERR-BUSY).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Mỗi dòng áp ĐÚNG luật như <see cref="Edit"/>: <c>Validate</c> (chạy TRƯỚC bước bỏ qua dòng đã ở đúng trạng thái nên CHỈ xét dòng đang Sử dụng) đếm phòng ĐANG Sử dụng bằng MỘT truy vấn gom; dòng còn ⇒ CHILD_ACTIVE nêu số phòng,
    /// các dòng khác vẫn xử lý. Máy chủ KHÔNG ép cờ xác nhận — bước cảnh báo M6 (<see cref="CountReferencesBatch"/> + MỘT hộp chung) là của giao diện; từ chối ở M6 ⇒ giao diện KHÔNG gọi hàm này (R-02-04-12) [AI-PROPOSED; PRD Q3 điều phối đã chốt].
    /// Non-atomic, idempotent; mỗi dòng MỘT giao dịch SERIALIZABLE riêng (PerRow): ĐẦU giao dịch lấy khoá tồn của khách sạn (<see cref="IRoomStockLock"/>; chờ quá hạn ⇒ dòng lỗi ERR-BUSY), rồi ĐẾM LẠI phòng đang Sử dụng ngay trước khi ghi — phòng bật / thêm chen vào sau <c>Validate</c> vẫn bị chặn CHILD_ACTIVE (A-145) —
    /// rồi đếm phòng-đơn Booked / Checkin của loại ⇒ còn thì dòng lỗi STAY_ACTIVE (R-02-04-11, đề bài «tồn phòng» 2026-12-26; <c>Validate</c> KHÔNG đếm phòng-đơn);
    /// mốc UpdatedDate = <c>CatalogEditStamp.Next(…, ctx.Now)</c>. [Side-effect] MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        var result = await _batchExecutor.RunAsync<RoomType>(req,
            new BatchActionConfig<RoomType>
            {
                ActionName = "BatchDeactivate",
                Atomic = false,
                Irreversible = false,
                MaxSize = MaxBatchSize,
                Validate = async (entities, ctx, c) =>
                {
                    var activeRows = entities.Where(e => e.Status).ToList();   // dòng đã Ngừng sử dụng ⇒ coi là xong (bỏ qua ở IsAlreadyInTargetState), không chặn
                    if (activeRows.Count == 0) return new Dictionary<int, BatchActionFailure>();
                    var rooms = await _roomRepository.CountByRoomTypeAsync(activeRows.Select(e => e.Id).ToList(), c);   // MỘT truy vấn gom cho cả lô
                    return activeRows
                        .Where(e => rooms.TryGetValue(e.Id, out var count) && count.Active > 0)
                        .ToDictionary(e => e.Id, e => new BatchActionFailure { Id = e.Id, Message = ChildActiveMessage(rooms[e.Id].Active), Code = "CHILD_ACTIVE" });
                },
                IsAlreadyInTargetState = entity => !entity.Status,
                // Lô không Atomic ⇒ lõi chạy PerRow NGOÀI giao dịch ⇒ PerRow TỰ bọc MỘT giao dịch SERIALIZABLE cho từng loại phòng: ĐẾM LẠI phòng đang Sử dụng rồi ghi cùng giao dịch
                // (A-145, khuôn ServiceService.BatchDeactivate — A-143). Phòng được bật / thêm chen vào giữa Validate và lúc ghi ⇒ dòng bị loại CHILD_ACTIVE như Validate; bế tắc ⇒ MapFailure ⇒ CONCURRENT_WRITE.
                PerRow = (entity, ctx, c) => _transaction.ExecuteInTransactionAsync(async () =>
                {
                    // R-02-04-11 (đề bài «tồn phòng» 2026-12-26): khoá tồn của khách sạn ĐẦU giao dịch của dòng (cùng khoá với lệnh tạo đơn), rồi CHILD_ACTIVE như cũ, rồi MỚI: còn phòng-đơn Booked / Checkin ⇒ STAY_ACTIVE.
                    await _stockLock.LockAsync([], c);
                    var rooms = await _roomRepository.CountByRoomTypeAsync([entity.Id], c);
                    if (rooms.TryGetValue(entity.Id, out var count) && count.Active > 0)
                        throw new BatchRowException(ChildActiveMessage(count.Active), "CHILD_ACTIVE");
                    var stays = await CountOpenStaysAsync(entity.Id, c);
                    if (stays > 0)
                        throw new BatchRowException(StayActiveMessage(stays), CodeStayActive);
                    entity.Status = false;
                    entity.UpdatedDate = CatalogEditStamp.Next(entity.UpdatedDate, entity.CreatedDate, ctx.Now);   // mốc luôn tăng dù đồng hồ lệch (khoá lạc quan, review RoomType 2026-12-02)
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    await _repository.SaveChangesAsync(c);
                }, System.Data.IsolationLevel.Serializable, c),
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // deadlock ⇒ CONCURRENT_WRITE, concurrency token ⇒ ERR-STATE (review N1 / N9)
                AuditAction = "BatchDeactivate RoomType"
            }, ct);
        // Đổi trạng thái loại phòng đã ghép đổi số đẩy lên kênh (R-16-04-2); dòng bị chặn xếp thừa cũng vô hại.
        await _channelStock.EnqueueRoomTypesAsync([.. req.SelectedIds], ct);
        return result;
    }
}
