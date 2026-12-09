using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using PTCore.Application;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần HÀNG LOẠT của <see cref="NotificationTemplateService"/> (R-14-01-35 … -38): BatchActivate · BatchDeactivate · BatchDelete qua <see cref="IBatchActionExecutor"/> của lõi. Chỉ mẫu của khách sạn đang mở — dòng khách sạn khác bị bộ lọc phạm vi làm thành NOT_FOUND;
/// KHÔNG so <c>RowVersion</c> đã nạp theo lô (người dùng không gửi) nhưng cột vẫn là concurrency token: hàng bị sửa / xoá chen giữa lúc bộ chạy lô nạp và lúc ghi ⇒ dòng <c>CONCURRENT_WRITE</c> «tải lại» (<see cref="MapWriteConflict"/>, A-145). Bật và Tắt CÓ cờ xác nhận xử lý từng dòng độc lập; HAI đường chạy <c>Atomic</c>: Xoá lô (luật khung cho xoá có đếm tham chiếu — dòng bị chặn vẫn loại từng dòng) và Tắt lô KHÔNG cờ
/// (ngoại lệ của R-14-01-37: phép kiểm cờ nằm trong giao dịch ghi) — ở hai đường này lỗi lúc GHI làm rollback cả lô. Mỗi mẫu đổi / xoá có dòng <c>adm.Log</c> riêng (<c>RowAuditAction</c>) cạnh dòng tổng kết của executor (R-14-01-29).
/// </summary>
public partial class NotificationTemplateService
{
    /// <summary>Xoá THẬT hàng loạt: dòng đang hoạt động (TEMPLATE_ACTIVE) và dòng còn tham chiếu (IN_USE) bị loại, dòng còn lại vẫn xoá (R-14-01-38).</summary>
    /// <param name="req">Tối đa 100 Id + <c>ConfirmIrreversible = true</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>[Rule] Cùng luật với Xoá đơn; kiểm và đếm TRONG giao dịch của lô (<c>ValidateInTransaction</c> ⇒ SERIALIZABLE) nên bản ghi tham chiếu chen vào giữa không làm mất mẫu. [Side-effect] Xoá hàng + dòng nhật ký mỗi mẫu + dòng tổng kết.</remarks>
    public Task<APIResponse<BatchActionResult>> BatchDeleteAsync(BatchActionRequest req, CancellationToken ct = default)
        => _batchExecutor.RunAsync<NotificationTemplate>(req,
            new BatchActionConfig<NotificationTemplate>
            {
                ActionName = "BatchDelete",
                Atomic = true,
                Irreversible = true,
                MaxSize = MaxBatchSize,
                ValidateInTransaction = async (entities, ctx, c) =>
                {
                    var ids = entities.Select(x => x.Id).ToList();
                    // Đọc lại cờ trong giao dịch: danh sách của executor được nạp TRƯỚC giao dịch.
                    var active = (await _repository.GetAllAsync(x => ids.Contains(x.Id) && x.IsActive, c)).Select(x => x.Id).ToHashSet();
                    var failures = active.ToDictionary(id => id, id => new BatchActionFailure { Id = id, Message = MSG_TEMPLATE_ACTIVE, Code = "TEMPLATE_ACTIVE" });

                    var rest = ids.Where(id => !failures.ContainsKey(id)).ToList();
                    if (rest.Count == 0) return failures;

                    foreach (var (id, total) in await CountReferenceTotalsAsync(rest, c))
                        failures[id] = new BatchActionFailure { Id = id, Message = InUseMessage(total), Code = "IN_USE" };
                    return failures;
                },
                PerRow = (entity, ctx, c) =>
                {
                    _repository.Delete(entity);
                    return Task.CompletedTask;
                },
                RowAuditAction = (entity, ctx) => DeleteLogLine(entity),
                MapFailure = MapWriteConflict,
                AuditAction = "BatchDelete NotificationTemplate"
            }, ct);

    /// <summary>Bật hàng loạt — không điều kiện chặn, không cảnh báo <c>{{OptOutText}}</c>; dòng đã bật tính thành công, không ghi (R-14-01-36).</summary>
    /// <param name="req">Tối đa 100 Id.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    public Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default)
        => _batchExecutor.RunAsync<NotificationTemplate>(req, ActiveFlagConfig("BatchActivate", true), ct);

    /// <summary>Tắt hàng loạt.</summary>
    /// <param name="req">Tối đa 100 Id + <c>ConfirmInUse</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng; hoặc cảnh báo (<c>Field = ConfirmInUse</c>) khi còn quy tắc hoạt động dùng mà thiếu xác nhận — KHÔNG ghi mẫu nào.</returns>
    /// <remarks>
    /// [Rule] Có <c>ConfirmInUse</c>: từng dòng độc lập (R-14-01-35), không đếm. Thiếu <c>ConfirmInUse</c>: lô chạy <c>Atomic</c> để phép đếm quy tắc hoạt động nằm TRONG giao dịch ghi
    /// (<c>ValidateInTransaction</c> của lõi ⇒ SERIALIZABLE — quy tắc không chen được vào giữa lúc đếm và lúc ghi); tổng &gt; 0 ⇒ loại MỌI dòng của lượt rồi trả cảnh báo, kể cả khi gọi thẳng API (R-14-01-37).
    /// Đánh đổi: ở lượt KHÔNG cờ, lỗi lúc ghi một dòng (người khác sửa chen, deadlock) làm cả lô rollback; deadlock được dịch thành câu «tải lại» (<c>MapFailure</c>, A-140). Chỉ dòng ĐANG hoạt động được đếm (dòng đã ngừng bị bộ chạy lô bỏ qua trước đó);
    /// dòng khách sạn khác không lọt vào phép đếm (bộ chạy lô trả NOT_FOUND).
    /// [Side-effect] Ghi cờ + dòng nhật ký mỗi mẫu đổi + dòng tổng kết của lõi (lượt bị từ chối chỉ có dòng tổng kết).
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(NotificationTemplateBatchDeactivateRequest req, CancellationToken ct = default)
    {
        var config = ActiveFlagConfig("BatchDeactivate", false);
        if (req.ConfirmInUse)
            return await _batchExecutor.RunAsync<NotificationTemplate>(req, config, ct);

        // Lượt không cờ KHÔNG dùng bộ nhớ chống gửi trùng: lượt bị từ chối có dòng đã ngừng bị lõi coi là «thành công một phần» rồi nhớ 15 phút — gửi lại cùng khoá sẽ nhận CONFIRM_REQUIRED cũ,
        // không kiểm lại và mất Field = ConfirmInUse. Chạy lại an toàn vì dòng đã ngừng được bỏ qua. (Chuỗi rỗng = không có khoá.)
        req.IdempotencyKey = string.Empty;

        var blockingRules = 0;
        config.Atomic = true;
        config.ValidateInTransaction = async (entities, ctx, c) =>
        {
            blockingRules = (await _ruleRepository.CountByTemplateAsync(entities.Select(x => x.Id).ToList(), activeOnly: true, c)).Values.Sum();
            // [Guard] Còn quy tắc hoạt động dùng mà chưa xác nhận → loại mọi dòng của lượt, không ghi dòng nào.
            var refused = blockingRules > 0 ? entities : [];
            return refused.ToDictionary(x => x.Id, x => new BatchActionFailure { Id = x.Id, Message = DeactivateBatchWarning(blockingRules), Code = "CONFIRM_REQUIRED" });
        };

        var response = await _batchExecutor.RunAsync<NotificationTemplate>(req, config, ct);
        return blockingRules > 0 ? Fail<BatchActionResult>(DeactivateBatchWarning(blockingRules), nameof(req.ConfirmInUse)) : response;
    }

    /// <summary>Hàm làm gì: dựng cấu hình GỐC của lô bật / tắt cờ <c>IsActive</c> — mặc định từng dòng độc lập (<c>Atomic = false</c>; lượt Tắt không cờ đổi sang <c>Atomic</c> ở <see cref="BatchDeactivateAsync"/>), bỏ qua dòng đã ở đúng trạng thái, điền cột sửa từ <c>ctx</c>, một dòng nhật ký mỗi mẫu đổi. Tác dụng phụ: không.</summary>
    private BatchActionConfig<NotificationTemplate> ActiveFlagConfig(string actionName, bool target)
        => new()
        {
            ActionName = actionName,
            Atomic = false,
            Irreversible = false,
            MaxSize = MaxBatchSize,
            IsAlreadyInTargetState = entity => entity.IsActive == target,
            PerRow = (entity, ctx, c) =>
            {
                entity.IsActive = target;
                entity.UpdatedDate = ctx.Now;
                entity.UpdatedUser = ctx.ActorId;
                _repository.Update(entity);
                return Task.CompletedTask;
            },
            RowAuditAction = (entity, ctx) => ActiveChangeLine(!target, target),
            MapFailure = MapWriteConflict,
            AuditAction = $"{actionName} NotificationTemplate"
        };

    /// <summary>
    /// Hàm làm gì: dịch lỗi ghi TRANH CHẤP của lô (Tắt lô <c>Atomic</c> SERIALIZABLE, Xoá lô, Bật / Tắt từng dòng) thành câu «tải lại» mã <c>CONCURRENT_WRITE</c> thay vì «Lỗi xử lý bản ghi» chung của lõi:
    /// nạn nhân deadlock 1205 (A-140) và <see cref="DbUpdateConcurrencyException"/> — <c>RowVersion</c> ([Timestamp]) làm câu UPDATE / DELETE chạm 0 dòng khi người khác sửa / xoá chen giữa lúc bộ chạy lô nạp và lúc ghi
    /// (A-145; cùng câu với quy tắc thông báo). Trả về: lỗi dòng hoặc null ⇒ lõi xử lý như cũ. Tác dụng phụ: không.
    /// </summary>
    private static BatchRowException? MapWriteConflict(Exception exception)
    {
        if (SqlConcurrencyErrors.IsDeadlock(exception))
            return new BatchRowException(NotificationTemplateRules.ConcurrentWriteMessage, NotificationTemplateRules.CodeConcurrentWrite);
        for (var e = exception; e is not null; e = e.InnerException)
            if (e is DbUpdateConcurrencyException)
                return new BatchRowException(NotificationTemplateRules.ConcurrentWriteMessage, NotificationTemplateRules.CodeConcurrentWrite);
        return null;
    }
}
