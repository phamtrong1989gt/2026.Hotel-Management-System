using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần THAO TÁC HÀNG LOẠT của <see cref="PartnerGroupService"/> (R-03-01-12/13, PRD 5.10–5.12): BatchDelete · BatchActivate · BatchDeactivate qua <see cref="IBatchActionExecutor"/> của lõi — nhật ký lô = MỘT dòng tổng kết do executor ghi (KHÔNG <c>AddLogAsync</c> trong <c>PerRow</c>; PRD 9.13 / DEVIATION D2).
/// Executor nạp dòng bằng <c>Set&lt;PartnerGroup&gt;()</c> của <c>OperationalContext</c> nên bộ lọc phạm vi khách sạn (lớp 1) làm dòng của khách sạn khác thành NOT_FOUND; ghi qua <c>_repository.Update / Delete</c> (có phạm vi, lớp 2). Không cache danh mục để làm mới (entity theo khách sạn).
/// </summary>
public partial class PartnerGroupService
{
    /// <summary>Xoá THẬT hàng loạt nhóm đối tác — dòng còn tham chiếu bị loại (IN_USE), dòng hợp lệ vẫn xoá (R-03-01-13).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100) + <c>ConfirmIrreversible = true</c> bắt buộc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng (thành công / thất bại kèm mã).</returns>
    /// <remarks>
    /// [Rule] Cùng luật với <see cref="Delete"/> (đối xứng — R57): <c>ValidateInTransaction</c> đếm năm bảng bằng MỘT truy vấn gom mỗi bảng cho cả lô; dòng còn tham chiếu ⇒ IN_USE "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ nguyên;
    /// dòng không còn (hoặc thuộc khách sạn khác — không thấy được) ⇒ NOT_FOUND (do executor). Đếm TRONG giao dịch xoá của lô (lõi chạy SERIALIZABLE khi khai <c>ValidateInTransaction</c>) nên tham chiếu chen vào giữa lúc kiểm và lúc xoá
    /// không làm mất nhóm (A-140 C3, lessons #26, PRD 9.7); hai lô tranh chấp có thể bế tắc ⇒ cả lô rollback, người dùng thực hiện lại.
    /// [Side-effect] Atomic: lỗi bất ngờ ở một dòng thì cả lô rollback (bế tắc 1205 ⇒ CONCURRENT_WRITE, token chạm 0 dòng ⇒ ERR-STATE qua <c>MapFailure</c> — A-145); MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeleteAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<PartnerGroup>(req,
            new BatchActionConfig<PartnerGroup>
            {
                ActionName = "BatchDelete",
                Atomic = true,
                Irreversible = true,
                MaxSize = MaxBatchSize,
                ValidateInTransaction = async (entities, ctx, c) =>
                {
                    var counts = await CountReferencesAsync(entities.Select(e => e.Id).ToList(), c);   // MỘT truy vấn gom mỗi bảng cho cả lô — cùng DbContext / giao dịch của lô
                    return entities
                        .Where(e => counts.Total(e.Id) > 0)
                        .ToDictionary(e => e.Id, e => new BatchActionFailure { Id = e.Id, Message = InUseMessage(counts.Total(e.Id)), Code = "IN_USE" });
                },
                PerRow = (entity, ctx, c) =>
                {
                    _repository.Delete(entity);
                    return Task.CompletedTask;
                },
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // concurrency token chạm 0 dòng ⇒ ERR-STATE; deadlock 1205 ⇒ CONCURRENT_WRITE (A-145)
                AuditAction = "BatchDelete PartnerGroup"
            }, ct);
    }

    /// <summary>Đặt Sử dụng hàng loạt — <c>Status = true</c> từng dòng, bỏ qua dòng đã Sử dụng (R-03-01-10).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Không cần xác nhận; non-atomic, idempotent (<c>IsAlreadyInTargetState</c>); điền UpdatedDate = <c>CatalogEditStamp.Next(…, ctx.Now)</c> (luôn tăng — A-145) / UpdatedUser = <c>ctx.ActorId</c> (R53.O, R-03-01-18). Tầng 3 tuỳ chỉnh vì bộ đặt sẵn đòi <c>Status</c> enum.
    /// [Side-effect] MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<PartnerGroup>(req,
            new BatchActionConfig<PartnerGroup>
            {
                ActionName = "BatchActivate",
                Atomic = false,
                Irreversible = false,
                MaxSize = MaxBatchSize,
                IsAlreadyInTargetState = entity => entity.Status,
                PerRow = (entity, ctx, c) =>
                {
                    entity.Status = true;
                    entity.UpdatedDate = CatalogEditStamp.Next(entity.UpdatedDate, entity.CreatedDate, ctx.Now);   // mốc luôn tăng — hộp Sửa đang mở thấy lệch (khoá lạc quan, A-145)
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    return Task.CompletedTask;
                },
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // concurrency token chạm 0 dòng ⇒ ERR-STATE; deadlock 1205 ⇒ CONCURRENT_WRITE (A-145)
                AuditAction = "BatchActivate PartnerGroup"
            }, ct);
    }

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>Status = false</c> từng dòng, bỏ qua dòng đã Ngừng; KHÔNG đếm tham chiếu (R-03-01-12) nhưng dòng đang chứa đối tác mặc định bị chặn DEFAULT_PARTNER_IN_GROUP (R-03-01-23).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Khác Zone / Floor: SRS MOD-03 chỉ ẩn nhóm khỏi ô chọn mới nên KHÔNG đếm tham chiếu và KHÔNG cờ xác nhận ở máy chủ (prep-prompt mục 2); MỘT luật chặn duy nhất (R-03-01-23, dev 2026-12-09): nhóm đang chứa đối tác mặc định «Khách lẻ» ⇒ DEFAULT_PARTNER_IN_GROUP nêu tên đối tác, các dòng khác vẫn xử lý.
    /// <c>Validate</c> (chạy TRƯỚC bước bỏ qua dòng đã Ngừng nên CHỈ xét dòng đang Sử dụng) tìm đối tác mặc định bằng MỘT truy vấn gom; <c>PerRow</c> TỰ bọc MỘT giao dịch SERIALIZABLE cho từng nhóm, TÌM LẠI đối tác mặc định rồi ghi cùng giao dịch (khuôn RoomType, A-145). Non-atomic, idempotent; điền UpdatedDate = <c>CatalogEditStamp.Next(…, ctx.Now)</c> (luôn tăng — A-145) / UpdatedUser từ <c>ctx</c>.
    /// [Side-effect] MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<PartnerGroup>(req,
            new BatchActionConfig<PartnerGroup>
            {
                ActionName = "BatchDeactivate",
                Atomic = false,
                Irreversible = false,
                MaxSize = MaxBatchSize,
                Validate = async (entities, ctx, c) =>
                {
                    var activeRows = entities.Where(e => e.Status).ToList();   // dòng đã Ngừng sử dụng ⇒ coi là xong (bỏ qua ở IsAlreadyInTargetState), không chặn
                    if (activeRows.Count == 0) return new Dictionary<int, BatchActionFailure>();
                    var defaults = await FindDefaultPartnerInGroupsAsync(activeRows.Select(e => e.Id).ToList(), c);   // MỘT truy vấn gom cho cả lô
                    return activeRows
                        .Where(e => defaults.ContainsKey(e.Id))
                        .ToDictionary(e => e.Id, e => new BatchActionFailure { Id = e.Id, Message = DefaultPartnerInGroupMessage(defaults[e.Id]), Code = DefaultPartnerInGroupCode });
                },
                IsAlreadyInTargetState = entity => !entity.Status,
                // Lô không Atomic ⇒ lõi chạy PerRow NGOÀI giao dịch ⇒ PerRow TỰ bọc MỘT giao dịch SERIALIZABLE cho từng nhóm: TÌM LẠI đối tác mặc định rồi ghi cùng giao dịch (A-145, khuôn RoomTypeService.BatchDeactivate).
                // Đối tác mặc định được chuyển vào nhóm giữa Validate và lúc ghi ⇒ dòng bị loại như Validate; bế tắc ⇒ MapFailure ⇒ CONCURRENT_WRITE.
                PerRow = (entity, ctx, c) => _transaction.ExecuteInTransactionAsync(async () =>
                {
                    var defaults = await FindDefaultPartnerInGroupsAsync([entity.Id], c);
                    if (defaults.TryGetValue(entity.Id, out var partnerName))
                        throw new BatchRowException(DefaultPartnerInGroupMessage(partnerName), DefaultPartnerInGroupCode);
                    entity.Status = false;
                    entity.UpdatedDate = CatalogEditStamp.Next(entity.UpdatedDate, entity.CreatedDate, ctx.Now);   // mốc luôn tăng — hộp Sửa đang mở thấy lệch (khoá lạc quan, A-145)
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    await _repository.SaveChangesAsync(c);
                }, System.Data.IsolationLevel.Serializable, c),
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // concurrency token chạm 0 dòng ⇒ ERR-STATE; deadlock 1205 ⇒ CONCURRENT_WRITE (A-145)
                AuditAction = "BatchDeactivate PartnerGroup"
            }, ct);
    }
}
