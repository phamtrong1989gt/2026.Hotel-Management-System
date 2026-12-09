using System.Data;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần HÀNG LOẠT của <see cref="TicketPriceEALCheckInService"/> (R-04-03-45/46) qua <see cref="IBatchActionExecutor"/> của lõi, KHÔNG atomic: MỖI dòng đúng MỘT giao dịch (executor gọi <c>PerRow</c> rồi <c>SaveChangesAsync</c> mà không bọc giao dịch nên <c>PerRow</c> tự bọc <see cref="ITransactionExecutor"/>).
/// Executor nạp dòng qua bộ lọc phạm vi khách sạn ⇒ dòng khách sạn khác là NOT_FOUND. Nhật ký lô = MỘT dòng tổng kết của executor + dòng từng trường của mỗi dòng đổi / xoá (R-04-03-41 buộc — ngoại lệ có điều kiện của R53.E, decisions.md).
/// </summary>
public partial class TicketPriceEALCheckInService
{
    /// <summary>Mã lỗi dòng: còn mốc giờ (R-04-03-22).</summary>
    private const string CodeHasItems = "HAS_ITEMS";

    /// <summary>Mã lỗi dòng: còn bản ghi tham chiếu (R-04-03-23).</summary>
    private const string CodeInUse = "IN_USE";

    /// <summary>Ngừng hoạt động hàng loạt — dòng đã tắt tính là không đổi (R-04-03-45).</summary>
    /// <param name="req">Lô đã chọn (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Tắt không điều kiện (R-04-03-10); dòng lỗi không làm hỏng dòng khác. Điền UpdatedDate / UpdatedUser từ <c>ctx</c>.
    /// [Side-effect] Mỗi dòng đổi: UPDATE + dòng nhật ký «Hoạt động» + EV-22 trong giao dịch của dòng; executor ghi thêm một dòng tổng kết.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        try
        {
            return await _batchExecutor.RunAsync<TicketPriceEALCheckIn>(req,
                new BatchActionConfig<TicketPriceEALCheckIn>
                {
                    ActionName = "BatchDeactivate",
                    Atomic = false,
                    Irreversible = false,
                    MaxSize = MaxBatchSize,
                    IsAlreadyInTargetState = entity => !entity.IsActive,
                    PerRow = async (entity, ctx, c) =>
                        await _transaction.ExecuteInTransactionAsync(async () =>
                        {
                            entity.IsActive = false;
                            entity.UpdatedDate = CatalogEditStamp.Next(entity.UpdatedDate, entity.CreatedDate, ctx.Now);   // một giờ chung cho cả lô nhưng mốc KHÔNG lùi (A-142)
                            entity.UpdatedUser = ctx.ActorId;
                            _repository.Update(entity);
                            await _logService.AddLogAsync(entity.Id, RatePriceChangeLog.ActiveChange(true, false));
                            await _repository.SaveChangesAsync(c);
                            await PublishPriceChangedAsync(entity, c);
                        }, cancellationToken: c),
                    MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // deadlock ⇒ CONCURRENT_WRITE, concurrency token UpdatedDate ⇒ ERR-STATE (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03)
                    AuditAction = "BatchDeactivate TicketPriceEALCheckIn",
                }, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<BatchActionResult>(ex); }
    }

    /// <summary>Xoá THẬT hàng loạt tiêu đề (R-04-03-46).</summary>
    /// <param name="req">Lô đã chọn (tối đa 100), <c>ConfirmIrreversible = true</c> bắt buộc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng; dòng còn mốc ⇒ HAS_ITEMS «Không thể xoá vì còn N mốc giờ», còn tham chiếu ⇒ IN_USE.</returns>
    /// <remarks>
    /// [Rule] <c>Validate</c> gom MỘT truy vấn đếm mốc cho cả lô để báo sớm; <c>PerRow</c> ĐẾM LẠI (mốc + DC-12) và xoá trong CÙNG giao dịch Serializable của dòng đó. Mốc chen vào giữa hai bước ⇒ dòng đó lỗi đúng câu và mã (thay câu chung của executor), dòng khác vẫn xoá.
    /// [Side-effect] Mỗi dòng xoá: DELETE + dòng nhật ký từng trường + EV-22; executor ghi thêm một dòng tổng kết.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeleteAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        try
        {
            var roomTypeNames = new Dictionary<int, string>();
            var partnerGroupNames = new Dictionary<int, string>();

            return await _batchExecutor.RunAsync<TicketPriceEALCheckIn>(req,
                new BatchActionConfig<TicketPriceEALCheckIn>
                {
                    ActionName = "BatchDelete",
                    Atomic = false,
                    Irreversible = true,
                    MaxSize = MaxBatchSize,
                    Validate = async (entities, ctx, c) =>
                    {
                        (roomTypeNames, partnerGroupNames) = await LoadNamesAsync(entities, c);
                        var counts = await _itemRepository.CountByHeaderAsync(entities.Select(x => x.Id).ToList(), c);
                        return counts.ToDictionary(x => x.Key, x => new BatchActionFailure { Id = x.Key, Message = TicketPriceEALRules.HasItemsMessage(x.Value), Code = CodeHasItems });
                    },
                    PerRow = async (entity, ctx, c) =>
                        await _transaction.ExecuteInTransactionAsync(async () =>
                        {
                            var block = await CheckDeleteBlockedAsync(entity.Id, c);
                            if (block is { } refused)
                                throw new BatchRowException(refused.Message, refused.Code);   // huỷ giao dịch của dòng; executor trả đúng câu + mã, không LogError (A-145)

                            _repository.Delete(entity);
                            foreach (var line in TicketPriceEALChangeLog.HeaderDeleted(entity, roomTypeNames.GetValueOrDefault(entity.RoomTypeId), partnerGroupNames.GetValueOrDefault(entity.PartnerGroupId)))
                                await _logService.AddLogAsync(entity.Id, line);
                            await _repository.SaveChangesAsync(c);
                            await PublishPriceChangedAsync(entity, c);
                        }, IsolationLevel.Serializable, c),
                    MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // deadlock ⇒ CONCURRENT_WRITE, concurrency token UpdatedDate ⇒ ERR-STATE (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03)
                    AuditAction = "BatchDelete TicketPriceEALCheckIn",
                }, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<BatchActionResult>(ex); }
    }
}
