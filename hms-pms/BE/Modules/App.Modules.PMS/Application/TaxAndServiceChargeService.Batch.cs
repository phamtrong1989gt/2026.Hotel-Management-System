using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần THAO TÁC HÀNG LOẠT của <see cref="TaxAndServiceChargeService"/> (R-02-13-8/10): BatchDelete · BatchActivate · BatchDeactivate qua <see cref="IBatchActionExecutor"/> của lõi — nhật ký lô = MỘT dòng tổng kết do executor ghi (KHÔNG <c>AddLogAsync</c> trong <c>PerRow</c>).
/// Executor nạp dòng bằng <c>Set&lt;TaxAndServiceCharge&gt;()</c> của <c>OperationalContext</c> nên bộ lọc phạm vi khách sạn (lớp 1) làm dòng của khách sạn khác thành NOT_FOUND; ghi qua <c>_repository.Update / Delete</c> (có phạm vi, lớp 2).
/// KHÔNG đếm tham chiếu (luôn 0 — R-02-13-8): hộp xác nhận hàng loạt theo số tham chiếu KHÔNG tồn tại.
/// Cả ba lô (A-145, chuẩn A-142 (1)): <c>MapFailure = HotelCatalogWriteErrors.MapBatchFailure</c> (bế tắc 1205 ⇒ <c>CONCURRENT_WRITE</c> «ghi cùng lúc»; concurrency token chạm 0 dòng ⇒ <c>ERR-STATE</c> «đã được người khác thay đổi»)
/// và mốc mới <c>CatalogEditStamp.Next(…, ctx.Now)</c> (LUÔN lớn hơn mốc cũ — hộp Sửa đang mở với mốc cũ nhận ERR-STATE thay vì đè).
/// </summary>
public partial class TaxAndServiceChargeService
{
    /// <summary>Xoá THẬT hàng loạt mức thuế phí — dòng là mức mặc định của khách sạn bị loại (DEFAULT_LEVEL_LOCKED), dòng hợp lệ vẫn xoá (R-02-13-10).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100) + <c>ConfirmIrreversible = true</c> bắt buộc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng (thành công / thất bại kèm mã).</returns>
    /// <remarks>
    /// [Rule] Cùng luật với <see cref="Delete"/> (đối xứng — R57): <c>ValidateInTransaction</c> đọc Hotel MỘT lần cho cả lô TRONG giao dịch xoá của lô (lõi chạy SERIALIZABLE — A-140 C3, lessons #26; phía Hotel cũng đọc lại mức trong giao dịch SERIALIZABLE trước khi đặt mặc định — A-145),
    /// dòng là mức mặc định ⇒ DEFAULT_LEVEL_LOCKED (giữ nguyên); dòng không còn (hoặc thuộc khách sạn khác — không thấy được) ⇒ NOT_FOUND (do executor). Dòng bị người khác sửa giữa lúc nạp và lúc xoá ⇒ concurrency token <c>UpdatedDate</c> làm cả lô rollback (ERR-STATE).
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
                ValidateInTransaction = async (entities, ctx, c) => await DefaultLevelFailuresAsync(entities, c),   // cùng DbContext / giao dịch SERIALIZABLE của lô
                PerRow = (entity, ctx, c) =>
                {
                    _repository.Delete(entity);
                    return Task.CompletedTask;
                },
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // A-145: người khác sửa chen ⇒ ERR-STATE; bế tắc SERIALIZABLE 1205 ⇒ CONCURRENT_WRITE — không «lỗi hệ thống»
                AuditAction = "BatchDelete TaxAndServiceCharge"
            }, ct);
    }

    /// <summary>Đặt Sử dụng hàng loạt — <c>Status = true</c> từng dòng, bỏ qua dòng đã Sử dụng (R-02-13-9).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Không cần xác nhận; non-atomic, idempotent (<c>IsAlreadyInTargetState</c>); điền UpdatedDate (<c>CatalogEditStamp.Next(…, ctx.Now)</c>) / UpdatedUser (<c>ctx.ActorId</c>) (R53.O, R-02-13-13). Tầng 3 tuỳ chỉnh vì bộ đặt sẵn đòi <c>Status</c> enum.
    /// Bật lại KHÔNG đụng luật mặc định của khách sạn (R-02-13-10 chỉ chặn tắt / đổi / xoá) nên không cần đọc lại cha trong giao dịch.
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
                    entity.UpdatedDate = CatalogEditStamp.Next(entity.UpdatedDate, entity.CreatedDate, ctx.Now);
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    return Task.CompletedTask;
                },
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // A-145: dòng bị người khác sửa chen ⇒ ERR-STATE từng dòng, không «lỗi hệ thống»
                AuditAction = "BatchActivate TaxAndServiceCharge"
            }, ct);
    }

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>Status = false</c> từng dòng, bỏ qua dòng đã Ngừng; dòng là mức mặc định của khách sạn bị chặn DEFAULT_LEVEL_LOCKED (R-02-13-10).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Mỗi dòng áp ĐÚNG luật như <see cref="Edit"/>: <c>ValidateInTransaction</c> (CHỈ xét dòng đang Sử dụng) đọc Hotel MỘT lần cho cả lô TRONG giao dịch ghi của lô (A-140 C3: «Tax BatchDeactivate đọc mức mặc định của Hotel trong giao dịch»);
    /// dòng là mức mặc định ⇒ DEFAULT_LEVEL_LOCKED, các dòng khác vẫn xử lý. <c>ValidateInTransaction</c> chỉ dùng được cho lô Atomic ⇒ lô này ATOMIC (SERIALIZABLE): lỗi bất ngờ ở một dòng (người khác sửa chen — ERR-STATE; bế tắc — CONCURRENT_WRITE) thì cả lô rollback, người dùng thực hiện lại.
    /// KHÔNG hộp xác nhận theo số tham chiếu (luôn 0). Idempotent (dòng đã Ngừng bỏ qua); điền UpdatedDate (<c>Next(…, ctx.Now)</c>) / UpdatedUser từ <c>ctx</c>. [Side-effect] MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<TaxAndServiceCharge>(req,
            new BatchActionConfig<TaxAndServiceCharge>
            {
                ActionName = "BatchDeactivate",
                Atomic = true,   // ValidateInTransaction chỉ cho lô Atomic (lõi) — A-140 C3
                Irreversible = false,
                MaxSize = MaxBatchSize,
                ValidateInTransaction = async (entities, ctx, c) => await DefaultLevelFailuresAsync(entities.Where(e => e.Status).ToList(), c),   // dòng đã Ngừng sử dụng ⇒ coi là xong (bỏ qua ở IsAlreadyInTargetState), không chặn
                IsAlreadyInTargetState = entity => !entity.Status,
                PerRow = (entity, ctx, c) =>
                {
                    entity.Status = false;
                    entity.UpdatedDate = CatalogEditStamp.Next(entity.UpdatedDate, entity.CreatedDate, ctx.Now);
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    return Task.CompletedTask;
                },
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // A-145: lô atomic SERIALIZABLE — người khác sửa chen ⇒ ERR-STATE; bế tắc ⇒ CONCURRENT_WRITE
                AuditAction = "BatchDeactivate TaxAndServiceCharge"
            }, ct);
    }
}
