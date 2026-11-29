using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;
using Result = App.Modules.PMS.Application.DTO.EInvoiceProviderSaveResultDTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần GHI cấu hình của <see cref="EInvoiceProviderService"/>. Thứ tự chung (R-09-04-33): hình dạng <c>RequestId</c> → tra <c>RequestId</c> (TRƯỚC khi kiểm khoảng hiệu lực) → kiểm giá trị → MỘT giao dịch <c>Serializable</c>
/// (đọc lại dòng của khách sạn TRONG giao dịch → kiểm trạng thái, khoảng hiệu lực, xác nhận → ghi dòng + khoá riêng + nhật ký + <c>CommandRequest</c> <c>OK</c> — R-09-04-34).
/// Bảng không có chỉ mục duy nhất cho khoảng hiệu lực nên mức cô lập Serializable là chốt chống hai lệnh đồng thời: bên thua deadlock ⇒ ERR-BUSY, hoặc đọc thấy dòng mở đã đổi ⇒ ERR-STATE.
/// </summary>
public partial class EInvoiceProviderService
{
    /// <inheritdoc />
    /// <remarks>[Rule] Có dòng mở mà chưa xác nhận ⇒ CONFIRM_CLOSE_REQUIRED (không lưu); xác nhận một dòng KHÔNG còn là dòng mở ⇒ ERR-STATE (lưu). Hiệu lực từ không lớn hơn của dòng mở ⇒ trùng khoảng (R-09-04-12).</remarks>
    public async Task<APIResponse<Result>> CreateEInvoiceProvider(CreateEInvoiceProviderCommand model, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<Result>(requestId);
            if (shape is not null)
                return shape;
            var replay = await ReplayConfigAsync(requestId, ct);
            if (replay is not null)
                return replay;

            var invalid = EInvoiceProviderRules.ValidateCommon(model, out var input);
            if (invalid is not null)
                return EInvoiceResponses.Reject<Result>(invalid);
            var adapter = EInvoiceProviderAdapters.Find(input.ProviderCode);
            if (adapter is null)
                return EInvoiceResponses.Reject<Result>(EInvoiceProviderRules.NotInstalled(input.ProviderCode));
            if (EInvoiceProviderRules.CheckEndpoint(input.ApiEndpoint, input.Environment) is { } endpointError)
                return EInvoiceResponses.Reject<Result>(endpointError);
            var context = new EInvoiceProviderKeyPlanContext(adapter, input.ProviderCode, ProviderChanged: false, HadUsername: false, HadSecret: false, new Dictionary<string, bool>());
            if (EInvoiceProviderKeyPlanner.Plan(context, input.ApiUsername, model.ApiSecret, model.Keys, out var plan) is { } keyError)
                return EInvoiceResponses.Reject<Result>(keyError);

            var response = await _transaction.ExecuteInTransactionAsync(
                () => InsertAsync(requestId, model.ConfirmCloseConfigId, input, plan, ct), IsolationLevel.Serializable, ct);
            if (response is null)
                return await RejectStaleAsync(requestId, ct);

            if (!response.Status)
                return await EInvoiceResponses.UnlessReplayedAsync(response, () => ReplayConfigAsync(requestId, ct));
            await FillItemAsync(response.Data, ct);
            return response;
        }
        catch (EInvoiceSecretUnreadableException ex) { return SecretUnreadable(requestId, ex); }
        catch (Exception ex) when (ex is not OperationCanceledException && ConcurrentWriteConflict.IsConflict(ex))
        {
            return await BusyAsync(requestId, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<Result>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Trong giao dịch: nạp dòng (403 / NOT_FOUND) → mốc đối chiếu (ERR-STATE) → ô khoá của dòng đã dùng (FIELD_LOCKED) → bộ chuyển đổi (giữ mã cũ đã mất bộ vẫn sửa được — R-09-04-23) → địa chỉ → khoá → khoảng hiệu lực → xác nhận xoá giá trị → ghi.
    /// Sửa KHÔNG đổi hoá đơn nào (R-09-04-18). R-09-04-17 (bỏ token đệm): đợt 1 chưa có token đệm nên không có việc gì ở đây — làm cùng bước Ký.
    /// </remarks>
    public async Task<APIResponse<Result>> Edit(EditEInvoiceProviderCommand model, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<Result>(requestId);
            if (shape is not null)
                return shape;
            var replay = await ReplayConfigAsync(requestId, ct);
            if (replay is not null)
                return replay;

            var invalid = EInvoiceProviderRules.ValidateCommon(model, out var input);
            if (invalid is not null)
                return EInvoiceResponses.Reject<Result>(invalid);
            if (model.IsActive is null)
                return EInvoiceResponses.Reject<Result>(EInvoiceProviderRules.Required("Đang hoạt động", nameof(model.IsActive)));
            if (model.ExpectedIsActive is null)
                return EInvoiceResponses.Reject<Result>(EInvoiceProviderRules.Required("Trạng thái lúc mở hộp", nameof(model.ExpectedIsActive)));

            var response = await _transaction.ExecuteInTransactionAsync(() => UpdateAsync(requestId, model, input, ct), IsolationLevel.Serializable, ct);
            if (response is null)
                return await RejectStaleAsync(requestId, ct);

            if (!response.Status)
                return await EInvoiceResponses.UnlessReplayedAsync(response, () => ReplayConfigAsync(requestId, ct));
            await FillItemAsync(response.Data, ct);
            return response;
        }
        catch (EInvoiceSecretUnreadableException ex) { return SecretUnreadable(requestId, ex); }
        catch (Exception ex) when (ex is not OperationCanceledException && ConcurrentWriteConflict.IsConflict(ex))
        {
            return await BusyAsync(requestId, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<Result>(ex); }
    }

    /// <summary>Thân giao dịch của lệnh Thêm; <c>null</c> = trạng thái đã đổi (người gọi lưu ERR-STATE ở giao dịch riêng).</summary>
    private async Task<APIResponse<Result>?> InsertAsync(string requestId, int? confirmedOpenId, EInvoiceProviderInput input, EInvoiceProviderKeyPlan plan, CancellationToken ct)
    {
        var rows = await _configs.GetRowsAsync(ct);
        var open = rows.Where(x => x.IsActive && x.EffectiveTo is null).OrderByDescending(x => x.EffectiveFrom).ThenByDescending(x => x.Id).FirstOrDefault();
        if (confirmedOpenId is { } confirmed && confirmed != open?.Id)
            return null;
        if (open is not null && input.EffectiveFrom <= EInvoiceProviderRules.ToVietnamSecond(open.EffectiveFrom))
            return EInvoiceResponses.Reject<Result>(EInvoiceProviderRules.Overlap(open.Id));
        // Dòng mở được đóng tại Hiệu lực từ mới nên không tính; dòng mới luôn mở.
        var clash = FirstOverlap(rows, open?.Id, input.EffectiveFrom, to: null);
        if (clash is not null)
            return EInvoiceResponses.Reject<Result>(EInvoiceProviderRules.Overlap(clash.Id));
        if (open is not null && confirmedOpenId is null)
            return await ConfirmCloseAsync(open, input, ct);

        // Nạp dòng sắp đóng TRƯỚC khi ghi gì: nạp phải giải mã khoá của dòng — khoá hệ thống sai / thiếu thì dừng ở đây với câu rõ, chưa mã hoá hay ghi dòng mới.
        var previous = open is null
            ? null
            : await EInvoiceSecretUnreadableException.GuardAsync(() => _configs.GetByIdAsync(open.Id, asNoTracking: false, cancellationToken: ct))
                ?? throw new InvalidOperationException($"Dòng cấu hình {open.Id} vừa đọc trong giao dịch không còn.");

        var now = AppClock.Now;
        var userId = _currentUser.UserId;
        var config = new EInvoiceProviderConfig
        {
            ProviderCode = input.ProviderCode, TemplateNo = input.TemplateNo, SeriesSymbol = input.SeriesSymbol, ApiEndpoint = input.ApiEndpoint, ApiUsername = input.ApiUsername,
            ApiSecret = plan.Secret.NewValue, EnvironmentLabel = input.Environment, IsActive = true, EffectiveFrom = input.EffectiveFrom, CreatedDate = now, CreatedUser = userId,
        };
        // HotelId do repository có phạm vi đóng dấu (A-83). Id chỉ có sau lần lưu đầu — khoá riêng, nhật ký ghi sau, cùng giao dịch.
        await _configs.AddAsync(config, ct);
        await _configs.SaveChangesAsync(ct);

        foreach (var change in plan.Keys.Where(x => x.Action == EInvoiceSecretAction.Replace))
            await _values.AddAsync(new EInvoiceProviderConfigValue { ProviderConfigId = config.Id, KeyName = change.Name, Value = change.NewValue, CreatedDate = now, CreatedUser = userId }, ct);

        int? closedId = null;
        if (previous is not null)
        {
            previous.EffectiveTo = input.EffectiveFrom;
            previous.UpdatedDate = now;
            previous.UpdatedUser = userId;
            closedId = previous.Id;
            await _logService.AddLogAsync(previous.Id, EInvoiceProviderChangeLog.Closed(input.EffectiveFrom, config.Id));
        }

        await _logService.AddLogAsync(config.Id, EInvoiceProviderChangeLog.Created(EInvoiceProviderSnapshot.From(config)));
        await _configs.SaveChangesAsync(ct);

        var result = new Result { ConfigId = config.Id, ClosedConfigId = closedId, ResultCode = CommandRequestGuard.CodeOk };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return APIResponseWith<Result>.StatusOk(result);
    }

    /// <summary>Thân giao dịch của lệnh Sửa; <c>null</c> = trạng thái đã đổi.</summary>
    private async Task<APIResponse<Result>?> UpdateAsync(string requestId, EditEInvoiceProviderCommand model, EInvoiceProviderInput input, CancellationToken ct)
    {
        var config = await EInvoiceSecretUnreadableException.GuardAsync(() => _configs.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct));
        if (config is null)
            return EInvoiceResponses.Reject<Result>(new EInvoiceInputError(EInvoiceCodes.NotFound, EInvoiceCodes.MsgNotFound));
        if (model.ExpectedIsActive != config.IsActive || !EInvoiceProviderRules.SameMoment(config.EffectiveTo, EInvoiceProviderRules.ToVietnamSecond(model.ExpectedEffectiveTo)))
            return null;

        var usedCount = (await _invoices.CountByProviderConfigAsync([config.Id], ct)).GetValueOrDefault(config.Id);
        if (usedCount > 0 && CheckLocked(config, model, input) is { } locked)
            return EInvoiceResponses.Reject<Result>(locked);

        var providerChanged = !string.Equals(input.ProviderCode, config.ProviderCode, StringComparison.Ordinal);
        var adapter = EInvoiceProviderAdapters.Find(input.ProviderCode);
        if (adapter is null && providerChanged)
            return EInvoiceResponses.Reject<Result>(EInvoiceProviderRules.NotInstalled(input.ProviderCode));
        if (EInvoiceProviderRules.CheckEndpoint(input.ApiEndpoint, input.Environment) is { } endpointError)
            return EInvoiceResponses.Reject<Result>(endpointError);

        var values = await EInvoiceSecretUnreadableException.GuardAsync(() => _values.GetTrackedByConfigAsync(config.Id, ct));
        var context = new EInvoiceProviderKeyPlanContext(
            adapter, input.ProviderCode, providerChanged, config.ApiUsername is not null, config.ApiSecret is not null,
            values.ToDictionary(x => x.KeyName, x => x.Value is not null, StringComparer.Ordinal));
        if (EInvoiceProviderKeyPlanner.Plan(context, input.ApiUsername, model.ApiSecret, model.Keys, out var plan) is { } keyError)
            return EInvoiceResponses.Reject<Result>(keyError);

        // Mốc không đổi (cùng giây) thì giữ nguyên giá trị đang lưu để không ghi / nhật ký đổi giả.
        var from = EInvoiceProviderRules.SameMoment(config.EffectiveFrom, input.EffectiveFrom) ? config.EffectiveFrom : input.EffectiveFrom;
        var sentTo = EInvoiceProviderRules.ToVietnamSecond(model.EffectiveTo);
        var to = EInvoiceProviderRules.SameMoment(config.EffectiveTo, sentTo) ? config.EffectiveTo : sentTo;
        if (to is { } end && end <= from)
            return EInvoiceResponses.Reject<Result>(new EInvoiceInputError(EInvoiceCodes.EffectiveToInvalid, EInvoiceProviderRules.MsgEffectiveTo, nameof(model.EffectiveTo)));
        if (model.IsActive!.Value && FirstOverlap(await _configs.GetRowsAsync(ct), config.Id, from, to) is { } clash)
            return EInvoiceResponses.Reject<Result>(EInvoiceProviderRules.Overlap(clash.Id));

        if (usedCount > 0 && plan.Removed.Count > 0 && model.ConfirmRemoveValues != true)
            return ConfirmRemove(plan, usedCount);

        var now = AppClock.Now;
        var userId = _currentUser.UserId;
        var before = EInvoiceProviderSnapshot.From(config);
        config.ProviderCode = input.ProviderCode;
        config.TemplateNo = input.TemplateNo;
        config.SeriesSymbol = input.SeriesSymbol;
        config.ApiEndpoint = input.ApiEndpoint;
        config.ApiUsername = input.ApiUsername;
        config.EnvironmentLabel = input.Environment;
        config.IsActive = model.IsActive!.Value;
        config.EffectiveFrom = from;
        config.EffectiveTo = to;
        // Giữ ⇒ KHÔNG gán (EF không ghi lại cột khoá).
        if (plan.Secret.Action != EInvoiceSecretAction.Keep)
            config.ApiSecret = plan.Secret.NewValue;
        config.UpdatedDate = now;
        config.UpdatedUser = userId;

        foreach (var change in plan.Keys.Where(x => x.Action != EInvoiceSecretAction.Keep))
        {
            var row = values.FirstOrDefault(x => string.Equals(x.KeyName, change.Name, StringComparison.Ordinal));
            if (row is null)
            {
                await _values.AddAsync(new EInvoiceProviderConfigValue { ProviderConfigId = config.Id, KeyName = change.Name, Value = change.NewValue, CreatedDate = now, CreatedUser = userId }, ct);
                continue;
            }
            row.Value = change.NewValue;   // Clear ⇒ null, giữ dòng (A-100)
            row.UpdatedDate = now;
            row.UpdatedUser = userId;
        }

        List<string> lines = [EInvoiceProviderChangeLog.EditOperation, .. EInvoiceProviderChangeLog.Changed(before, EInvoiceProviderSnapshot.From(config)), .. EInvoiceProviderChangeLog.Secrets(plan)];
        foreach (var line in lines)
            await _logService.AddLogAsync(config.Id, line);
        await _configs.SaveChangesAsync(ct);

        var result = new Result { ConfigId = config.Id, ResultCode = CommandRequestGuard.CodeOk };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return APIResponseWith<Result>.StatusOk(result);
    }

    // R-09-04-16: dòng đã được hoá đơn dùng khoá Nhà cung cấp, Mẫu số, Ký hiệu, Hiệu lực từ và khoá AccountTaxCode (kể cả thay hoặc xoá; để trống = giữ nên không tính).
    private static EInvoiceInputError? CheckLocked(EInvoiceProviderConfig config, EditEInvoiceProviderCommand model, EInvoiceProviderInput input)
    {
        if (!string.Equals(input.ProviderCode, config.ProviderCode, StringComparison.Ordinal))
            return EInvoiceProviderRules.Locked("Nhà cung cấp", nameof(model.ProviderCode));
        if (!string.Equals(input.TemplateNo, config.TemplateNo, StringComparison.Ordinal))
            return EInvoiceProviderRules.Locked("Mẫu số", nameof(model.TemplateNo));
        if (!string.Equals(input.SeriesSymbol, config.SeriesSymbol, StringComparison.Ordinal))
            return EInvoiceProviderRules.Locked("Ký hiệu", nameof(model.SeriesSymbol));
        if (!EInvoiceProviderRules.SameMoment(config.EffectiveFrom, input.EffectiveFrom))
            return EInvoiceProviderRules.Locked("Hiệu lực từ", nameof(model.EffectiveFrom));
        var touchesTaxCode = model.Keys?.Any(x => x?.KeyName == EInvoiceProviderAdapters.AccountTaxCodeKey
            && x.Value is { } value && (value.Length == 0 || !string.IsNullOrWhiteSpace(value))) == true;
        return touchesTaxCode ? EInvoiceProviderRules.Locked(EInvoiceProviderAdapters.AccountTaxCodeKey, EInvoiceProviderAdapters.AccountTaxCodeKey) : null;
    }

    private static EInvoiceProviderConfigRow? FirstOverlap(IEnumerable<EInvoiceProviderConfigRow> rows, int? excludeId, DateTime from, DateTime? to)
        => rows.Where(x => x.IsActive && x.Id != excludeId && EInvoiceProviderRules.Overlaps(from, to, x.EffectiveFrom, x.EffectiveTo))
            .OrderBy(x => x.EffectiveFrom).ThenBy(x => x.Id).FirstOrDefault();

    private async Task<APIResponse<Result>> ConfirmCloseAsync(EInvoiceProviderConfigRow open, EInvoiceProviderInput input, CancellationToken ct)
    {
        var confirm = new EInvoiceCloseConfirmDTO
        {
            OpenConfigId = open.Id,
            OpenProviderCode = open.ProviderCode,
            CloseAt = input.EffectiveFrom,
            Message = EInvoiceProviderRules.CloseMessage(open.Id, input.EffectiveFrom),
        };
        // R-09-04-14: chỉ cảnh báo khi ĐỔI nhà cung cấp mà còn hoá đơn đã ký chưa phát hành.
        if (!string.Equals(open.ProviderCode, input.ProviderCode, StringComparison.Ordinal))
        {
            var unissued = await _invoices.GetSignedUnissuedAsync(EInvoiceProviderRules.UnissuedListMax, ct);
            if (unissued.Total > 0)
            {
                confirm.UnissuedTotal = unissued.Total;
                confirm.UnissuedInvoiceIds = unissued.Ids;
                confirm.Warning = EInvoiceProviderRules.UnissuedWarning(unissued.Total, unissued.Ids, open.ProviderCode);
            }
        }
        var response = APIResponseWith<Result>.WithMessage(false, confirm.Message);
        response.Data = new Result { ResultCode = EInvoiceCodes.ConfirmCloseRequired, ConfirmClose = confirm };
        return response;
    }

    private static APIResponse<Result> ConfirmRemove(EInvoiceProviderKeyPlan plan, int usedCount)
    {
        var confirm = new EInvoiceRemoveConfirmDTO { KeyNames = plan.Removed.ToList(), UsedCount = usedCount, Message = EInvoiceProviderRules.RemoveMessage(plan.Removed, usedCount) };
        var response = APIResponseWith<Result>.WithMessage(false, confirm.Message);
        response.Data = new Result { ResultCode = EInvoiceCodes.RemoveValueConfirmRequired, ConfirmRemove = confirm };
        return response;
    }

    // Giao dịch đã rollback (không ghi gì). Log chỉ nêu LOẠI lỗi; câu trả về không lộ chi tiết (R-09-04-38). Không lưu theo RequestId.
    private APIResponse<Result> SecretUnreadable(string requestId, EInvoiceSecretUnreadableException error)
    {
        _logger.LogWarning("Không đọc được khoá đã lưu của cấu hình hoá đơn điện tử ({ErrorType}), RequestId {RequestId}", error.InnerException?.GetType().Name, requestId);
        return EInvoiceResponses.Reject<Result>(new EInvoiceInputError(EInvoiceCodes.SecretUnreadable, EInvoiceProviderRules.MsgSecretUnreadable));
    }

    private Task<APIResponse<Result>?> ReplayConfigAsync(string requestId, CancellationToken ct)
        => EInvoiceResponses.ReplayAsync<Result>(_guard, requestId, EInvoiceProviderRules.MsgStale, result => FillItemAsync(result, ct), ct);

    private async Task FillItemAsync(Result result, CancellationToken ct)
    {
        if (result.ConfigId is { } id)
            result.Item = await BuildDetailAsync(id, ct);
    }

    private Task<APIResponse<Result>> RejectStaleAsync(string requestId, CancellationToken ct)
        => _guard.RejectStateAsync<Result>(requestId, EInvoiceProviderRules.ReasonStale, EInvoiceProviderRules.MsgStale, ct, result => FillItemAsync(result, ct));

    // Hai lệnh đồng thời: giao dịch đã rollback ⇒ bên cùng RequestId đã thắng thì trả kết quả của nó, còn lại báo thử lại (không lưu).
    private async Task<APIResponse<Result>> BusyAsync(string requestId, CancellationToken ct)
    {
        _logger.LogInformation("Xung đột khi ghi cấu hình hoá đơn điện tử — huỷ giao dịch, tra lại RequestId {RequestId}", requestId);
        return await ReplayConfigAsync(requestId, ct)
            ?? EInvoiceResponses.Reject<Result>(new EInvoiceInputError(EInvoiceCodes.ErrBusy, EInvoiceProviderRules.MsgBusy));
    }
}
