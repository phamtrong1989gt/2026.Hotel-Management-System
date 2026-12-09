using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần HÀNG LOẠT của <see cref="NotificationRuleService"/> (R-14-02-74): BatchActivate · BatchDeactivate · BatchDelete qua <see cref="IBatchActionExecutor"/> của lõi. Chỉ quy tắc của khách sạn đang mở — dòng khách sạn khác bị bộ lọc phạm vi làm thành NOT_FOUND.
/// Dòng đăng ký của module khác bị loại ở cả ba thao tác (R-14-02-16). Mỗi dòng đổi / xoá có dòng <c>adm.Log</c> riêng (<c>RowAuditAction</c>) cạnh dòng tổng kết của executor (R-14-02-28).
/// HAI đường chạy <c>Atomic</c>: Xoá lô (dòng bị chặn vẫn loại từng dòng) và Bật lô KHÔNG cờ (phép kiểm mẫu + cảnh báo nằm trong giao dịch ghi) — ở hai đường này lỗi lúc GHI làm rollback cả lô. Bật có cờ và Tắt xử lý từng dòng độc lập.
/// Mỗi dòng được NẠP LẠI trong giao dịch trước khi ghi để không đè thay đổi người khác bằng bản đã nạp trước giao dịch.
/// </summary>
public partial class NotificationRuleService
{
    /// <summary>Xoá THẬT hàng loạt: dòng đang hoạt động (RULE_ACTIVE) và dòng đăng ký (REGISTERED_READONLY) bị loại, dòng còn lại vẫn xoá (R-14-02-74).</summary>
    /// <param name="req">Tối đa 100 Id + <c>ConfirmIrreversible = true</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>[Rule] Cùng luật với Xoá đơn; đọc lại cờ TRONG giao dịch của lô (<c>ValidateInTransaction</c> ⇒ SERIALIZABLE) nên quy tắc vừa được bật chen vào không bị xoá. [Side-effect] Xoá hàng + dòng nhật ký mỗi quy tắc + dòng tổng kết.</remarks>
    public Task<APIResponse<BatchActionResult>> BatchDeleteAsync(BatchActionRequest req, CancellationToken ct = default)
        => _batchExecutor.RunAsync<NotificationRule>(req,
            new BatchActionConfig<NotificationRule>
            {
                ActionName = "BatchDelete",
                Atomic = true,
                Irreversible = true,
                MaxSize = MaxBatchSize,
                ValidateInTransaction = async (entities, ctx, c) =>
                {
                    var ids = entities.Select(x => x.Id).ToList();
                    // Đọc lại trong giao dịch: danh sách của executor được nạp TRƯỚC giao dịch.
                    var current = (await _repository.GetAllAsync(x => ids.Contains(x.Id), c)).ToDictionary(x => x.Id);
                    var failures = new Dictionary<int, BatchActionFailure>();
                    foreach (var id in ids)
                    {
                        if (!current.TryGetValue(id, out var row))
                            failures[id] = Failure(id, ResponseMessages.NotFound, "NOT_FOUND");
                        else if (NotificationRuleRules.IsRegistered(row.TriggerCode, row.Channel))
                            failures[id] = Failure(id, NotificationRuleRules.RegisteredMessage, NotificationRuleRules.CodeRegisteredReadOnly);
                        else if (row.IsActive)
                            failures[id] = Failure(id, NotificationRuleRules.RuleActiveMessage, NotificationRuleRules.CodeRuleActive);
                    }
                    return failures;
                },
                PerRow = (entity, ctx, c) =>
                {
                    _repository.Delete(entity);
                    return Task.CompletedTask;
                },
                RowAuditAction = (entity, ctx) => DeleteLogLine(entity),
                MapFailure = MapWriteConflict,
                AuditAction = "BatchDelete NotificationRule"
            }, ct);

    /// <summary>Bật hàng loạt.</summary>
    /// <param name="req">Tối đa 100 Id + <c>ConfirmWarnings</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng; hoặc cảnh báo (<c>Field = ConfirmWarnings</c>) khi có cảnh báo mà thiếu xác nhận — KHÔNG bật dòng nào.</returns>
    /// <remarks>
    /// [Rule] Dòng có mẫu đã ngừng bị loại (TEMPLATE_INACTIVE), mẫu không khớp (TEMPLATE_MISMATCH), dòng đã bật tính thành công, không ghi (R-14-02-72, -74).
    /// Có <c>ConfirmWarnings</c>: từng dòng độc lập, mỗi dòng một giao dịch và kiểm mẫu TRONG giao dịch đó. Thiếu cờ: lô <c>Atomic</c> để phép kiểm mẫu và cảnh báo nằm TRONG giao dịch ghi (<c>ValidateInTransaction</c> ⇒ SERIALIZABLE);
    /// còn cảnh báo ⇒ loại MỌI dòng của lượt rồi trả cảnh báo, kể cả khi gọi thẳng API.
    /// [Side-effect] Ghi cờ + dòng nhật ký mỗi quy tắc đổi + dòng tổng kết của lõi (lượt bị từ chối chỉ có dòng tổng kết).
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchActivateAsync(NotificationRuleBatchActivateRequest req, CancellationToken ct = default)
    {
        var changed = new HashSet<int>();
        if (req.ConfirmWarnings)
        {
            var perRow = ActiveFlagConfig("BatchActivate", true, changed, async (entity, c) =>
            {
                var error = CheckActivation(entity, await LoadTemplatesAsync([entity.TemplateId ?? 0], c));
                if (error != null)
                    throw new BatchRowException(error.Message, error.Code);
            });
            return await _batchExecutor.RunAsync<NotificationRule>(req, perRow, ct);
        }

        // Lượt không cờ KHÔNG dùng bộ nhớ chống gửi trùng: lượt bị từ chối có dòng đã bật bị lõi coi là «thành công một phần» rồi nhớ 15 phút — gửi lại cùng khoá sẽ nhận CONFIRM_REQUIRED cũ,
        // không kiểm lại và mất Field = ConfirmWarnings. Chạy lại an toàn vì dòng đã bật được bỏ qua. (Chuỗi rỗng = không có khoá.)
        req.IdempotencyKey = string.Empty;

        var warnings = new List<string>();
        var config = ActiveFlagConfig("BatchActivate", true, changed, null);
        config.Atomic = true;
        config.ValidateInTransaction = async (entities, ctx, c) =>
        {
            var failures = new Dictionary<int, BatchActionFailure>();
            var fresh = new List<NotificationRule>();
            foreach (var entity in entities)
            {
                if (await ReloadAsync(entity, c)) fresh.Add(entity);
                else failures[entity.Id] = Failure(entity.Id, ResponseMessages.NotFound, "NOT_FOUND");
            }

            var templates = await LoadTemplatesAsync(fresh.Where(x => x.TemplateId != null).Select(x => x.TemplateId!.Value).ToList(), c);
            var activating = new List<NotificationRuleWarningInput>();
            foreach (var entity in fresh.Where(x => !x.IsActive))
            {
                var error = CheckActivation(entity, templates);
                if (error != null)
                    failures[entity.Id] = Failure(entity.Id, error.Message, error.Code);
                else
                    activating.Add(new NotificationRuleWarningInput(NotificationRuleRules.TriggerOf(entity.TriggerCode)!.Value, entity.LeadOffset, true));
            }

            warnings = await BuildWarningsAsync(activating, c);
            // [Guard] Có cảnh báo mà chưa xác nhận → loại mọi dòng của lượt, không bật dòng nào (R-14-02-74).
            return warnings.Count > 0
                ? entities.ToDictionary(x => x.Id, x => Failure(x.Id, JoinWarnings(warnings), NotificationRuleRules.CodeConfirmRequired))
                : failures;
        };

        var response = await _batchExecutor.RunAsync<NotificationRule>(req, config, ct);
        return warnings.Count > 0 ? Fail<BatchActionResult>(JoinWarnings(warnings), nameof(req.ConfirmWarnings)) : response;
    }

    /// <summary>Tắt hàng loạt — không cảnh báo; dòng đăng ký bị loại; dòng đã tắt tính thành công, không ghi (R-14-02-74).</summary>
    /// <param name="req">Tối đa 100 Id.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    public Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default)
        => _batchExecutor.RunAsync<NotificationRule>(req, ActiveFlagConfig("BatchDeactivate", false, [], null, reload: true), ct);

    /// <summary>
    /// Hàm làm gì: dựng cấu hình GỐC của lô bật / tắt cờ <c>IsActive</c> — từng dòng độc lập (lượt Bật không cờ đổi sang <c>Atomic</c> ở <see cref="BatchActivateAsync"/>), loại dòng đăng ký, bỏ qua dòng đã đúng trạng thái, điền cột sửa từ <c>ctx</c>, một dòng nhật ký mỗi quy tắc đổi.
    /// Tham số: <paramref name="changed"/> — nơi ghi Id các dòng thật sự đổi (dòng nhật ký chỉ cho dòng đó); <paramref name="check"/> — phép kiểm trong giao dịch của dòng (ném <see cref="BatchRowException"/>); <paramref name="reload"/> — nạp lại dòng trước khi ghi (đường Bật không cờ đã nạp ở phép kiểm của lô). Tác dụng phụ: không.
    /// </summary>
    private BatchActionConfig<NotificationRule> ActiveFlagConfig(
        string actionName, bool target, HashSet<int> changed, Func<NotificationRule, CancellationToken, Task>? check, bool reload = false)
        => new()
        {
            ActionName = actionName,
            Atomic = false,
            Irreversible = false,
            MaxSize = MaxBatchSize,
            Validate = (entities, ctx, c) => Task.FromResult(entities
                .Where(x => NotificationRuleRules.IsRegistered(x.TriggerCode, x.Channel))
                .ToDictionary(x => x.Id, x => Failure(x.Id, NotificationRuleRules.RegisteredMessage, NotificationRuleRules.CodeRegisteredReadOnly))),
            IsAlreadyInTargetState = entity => entity.IsActive == target,
            PerRow = async (entity, ctx, c) =>
            {
                if ((reload || check != null) && !await ReloadAsync(entity, c))
                    throw new BatchRowException(ResponseMessages.NotFound, "NOT_FOUND");
                if (entity.IsActive == target) return;   // người khác đã đổi từ lúc lô nạp dòng — không ghi, không nhật ký
                if (check != null) await check(entity, c);
                entity.IsActive = target;
                entity.UpdatedDate = CatalogEditStamp.Next(entity.UpdatedDate, entity.CreatedDate, ctx.Now);   // mốc luôn tăng theo giờ của lô ⇒ lệnh Sửa đang mở nhận ERR-STATE (A-140 C2, A-145)
                entity.UpdatedUser = ctx.ActorId;
                _repository.Update(entity);
                changed.Add(entity.Id);
            },
            RowAuditAction = (entity, ctx) => changed.Contains(entity.Id) ? ActiveChangeLine(!target, target) : null,
            MapFailure = MapWriteConflict,
            AuditAction = $"{actionName} NotificationRule"
        };

    /// <summary>Hàm làm gì: nạp lại dòng đang theo dõi từ CSDL (trong giao dịch hiện hành). Trả về: false khi dòng không còn. Tác dụng phụ: ghi đè giá trị của thực thể bằng giá trị CSDL.</summary>
    private async Task<bool> ReloadAsync(NotificationRule entity, CancellationToken ct)
    {
        if (!await _repository.ExistsAsync(entity.Id, ct)) return false;
        await _repository.ReloadEntityAsync(entity, ct);
        return true;
    }

    /// <summary>Hàm làm gì: dòng sắp được bật phải có mẫu cùng khách sạn, khớp và còn hoạt động (R-14-02-72). Trả về: lỗi hoặc null. Tác dụng phụ: không.</summary>
    private static NotificationRuleError? CheckActivation(NotificationRule entity, IReadOnlyDictionary<int, NotificationRuleTemplateInfo> templates)
    {
        var trigger = NotificationRuleRules.TriggerOf(entity.TriggerCode);
        if (trigger is null || entity.Channel is not { } channel)
            return new NotificationRuleError(nameof(entity.Channel), NotificationRuleRules.CodeRegisteredReadOnly, NotificationRuleRules.RegisteredMessage);
        var template = entity.TemplateId is { } id ? templates.GetValueOrDefault(id) : null;
        return NotificationRuleRules.CheckActivationTemplate(trigger.Value, channel, template);
    }

    private static BatchActionFailure Failure(int id, string message, string code) => new() { Id = id, Message = message, Code = code };

    /// <summary>
    /// Hàm làm gì: dịch lỗi ghi tranh chấp của lô thành câu cho người dùng (lõi mặc định «Lỗi xử lý bản ghi» chung): deadlock 1205 ⇒ <c>CONCURRENT_WRITE</c> câu «tải lại» của quy tắc;
    /// <c>UpdatedDate</c> (concurrency token) chạm 0 dòng vì người khác sửa / xoá chen ⇒ <c>ERR-STATE</c> qua <see cref="HotelCatalogWriteErrors.MapBatchFailure"/> (A-145). Trả về: lỗi dòng hoặc null. Tác dụng phụ: không.
    /// </summary>
    private static BatchRowException? MapWriteConflict(Exception exception)
        => SqlConcurrencyErrors.IsDeadlock(exception)
            ? new BatchRowException(NotificationRuleRules.ConcurrentWriteMessage, NotificationRuleRules.CodeConcurrentWrite)
            : HotelCatalogWriteErrors.MapBatchFailure(exception);
}
