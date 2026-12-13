using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

public partial class ShiftService
{
    /// <inheritdoc />
    /// <remarks>[Rule] R-10-06-3: chưa có dòng ⇒ mặc định, KHÔNG tạo dòng. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<ShiftSettingDTO>> GetSetting(CancellationToken ct = default)
    {
        try
        {
            var row = await GetSettingRowAsync(false, ct);
            var dto = ToSettingDto(row);
            await _userMapping.MapUserObjectAsync<ShiftSettingDTO, MinApplicationUserDTO>(dto);
            dto.KnownUserCount = await _shifts.CountDistinctUsersAsync(ct);   // A-108 điểm 4: COUNT(DISTINCT) ở CSDL, không nạp ca
            return APIResponseWith<ShiftSettingDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ShiftSettingDTO>(ex); }
    }

    private static ShiftSettingDTO ToSettingDto(ShiftSetting? row) => row is null
        ? new ShiftSettingDTO { SharedCashDrawer = ShiftRules.DefaultSharedCashDrawer }
        : new ShiftSettingDTO
        {
            HasRow = true, DifferenceThreshold = row.DifferenceThreshold, PayoutApprovalLimit = row.PayoutApprovalLimit, MaxRecountCount = row.MaxRecountCount,
            SharedCashDrawer = row.SharedCashDrawer, MaxShiftHours = row.MaxShiftHours,
            UpdatedDate = row.UpdatedDate, UpdatedUser = row.UpdatedUser,
        };

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-10-06-11…22: kiểm năm giá trị độc lập giao diện (sai ⇒ từ chối theo ô, không ghi, không lưu theo RequestId); tra RequestId; so <c>ExpectedUpdatedDate</c> với dòng hiện có (lệch hoặc chưa có dòng lúc mở mà nay đã có ⇒ ERR-STATE);
    /// chưa có dòng thì tạo (<c>UpdatedDate</c> = <c>CreatedDate</c>), có thì cập nhật cả năm giá trị một lượt (CF-24 đã bỏ ở #47, cột giữ nguyên không đụng); năm giá trị y nguyên ⇒ thành công, KHÔNG nhật ký, KHÔNG đổi <c>UpdatedDate</c>. KHÔNG thuộc TX-14 (không khoá <c>TimeSystem</c>).
    /// [Side-effect] INSERT / UPDATE ShiftSetting, nhật ký MỘT dòng mỗi trường đổi, CommandRequest — một giao dịch.
    /// </remarks>
    public Task<APIResponse<ShiftSettingSaveResultDTO>> SaveSetting(SaveShiftSettingCommand model, CancellationToken ct = default)
        => ExecuteAsync<ShiftSettingSaveResultDTO>(model.RequestId, () => ValidateSetting(model), (requestId, _) => RunSaveSettingAsync(requestId, model, ct), ct,
            () => Task.FromResult<(string Reason, string Message)?>((ShiftRules.ReasonSettingChanged, ShiftRules.MsgSettingChanged)),
            result => RebuildSettingAsync(result, ct));

    private static APIResponse<ShiftSettingSaveResultDTO>? ValidateSetting(SaveShiftSettingCommand model)
    {
        if (model.DifferenceThreshold is { } threshold && !ShiftRules.IsWholeMoney(threshold))
            return RejectField<ShiftSettingSaveResultDTO>(nameof(model.DifferenceThreshold), ShiftRules.MsgThresholdInvalid);
        if (model.PayoutApprovalLimit is { } limit && !ShiftRules.IsWholeMoney(limit))
            return RejectField<ShiftSettingSaveResultDTO>(nameof(model.PayoutApprovalLimit), ShiftRules.MsgPayoutLimitInvalid);
        if (model.MaxRecountCount is < 0 or > 99)
            return RejectField<ShiftSettingSaveResultDTO>(nameof(model.MaxRecountCount), ShiftRules.MsgMaxRecountInvalid);
        if (model.MaxShiftHours is < 1 or > 168)
            return RejectField<ShiftSettingSaveResultDTO>(nameof(model.MaxShiftHours), ShiftRules.MsgMaxShiftHoursInvalid);
        return null;
    }

    private async Task<ShiftAttempt<ShiftSettingSaveResultDTO>> RunSaveSettingAsync(string requestId, SaveShiftSettingCommand model, CancellationToken ct)
    {
        var row = await GetSettingRowAsync(true, ct);
        var me = _currentUser.UserId;
        var now = AppClock.Now;
        if (row is null ? model.ExpectedUpdatedDate is not null : model.ExpectedUpdatedDate != row.UpdatedDate)
            return ShiftAttempt<ShiftSettingSaveResultDTO>.State(ShiftRules.ReasonSettingChanged, ShiftRules.MsgSettingChanged);

        // Chưa có dòng ⇒ mốc «trước» là MẶC ĐỊNH đang chạy (két chung BẬT, decisions #49), không phải giá trị khởi tạo của thực thể — để nhật ký lần lưu đầu ghi đúng «đã đổi gì» (R-10-06-20).
        var before = row is null ? new ShiftSetting { SharedCashDrawer = ShiftRules.DefaultSharedCashDrawer } : Clone(row);
        List<string> lines;
        var changed = true;
        if (row is null)
        {
            row = new ShiftSetting { CreatedDate = now, CreatedUser = me, UpdatedDate = now };
            Apply(row, model);
            lines = ShiftChangeLog.Changed(before, row);
            await _settings.AddAsync(row, ct);
        }
        else
        {
            Apply(row, model);
            lines = ShiftChangeLog.Changed(before, row);
            changed = lines.Count > 0;
            if (changed)
            {
                row.UpdatedDate = now;
                row.UpdatedUser = me;
                _settings.Update(row);
            }
        }

        if (changed)
        {
            await _settings.SaveChangesAsync(ct);
            if (lines.Count == 0)
                lines = [ShiftChangeLog.CreatedWithDefaults];
            var id = row.Id.ToString();
            await _logService.AddLogsAsync(lines.Select(x => new LogLine("ShiftSetting", id, x)).ToList());
        }

        // A-108 điểm 3: bản LƯU ở CommandRequest.ResultJson là bản MỎNG — không UserObject (tên, ảnh); bản trả ra / phát lại dựng lại từ id (RebuildSettingAsync).
        var result = new ShiftSettingSaveResultDTO { ResultCode = CommandRequestGuard.CodeOk, Changed = changed, Setting = ToSettingDto(row) };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        await RebuildSettingAsync(result, ct);
        return ShiftAttempt<ShiftSettingSaveResultDTO>.Done(APIResponseWith<ShiftSettingSaveResultDTO>.StatusOk(result));
    }

    /// <summary>Dựng lại phần KHÔNG lưu của kết quả lưu tham số: người sửa (tên, ảnh qua lõi) và số người dùng đã biết — dùng cả khi trả lần đầu lẫn khi phát lại cùng RequestId.</summary>
    private async Task RebuildSettingAsync(ShiftSettingSaveResultDTO result, CancellationToken ct)
    {
        if (result.Setting is not { } setting)
            return;
        await _userMapping.MapUserObjectAsync<ShiftSettingDTO, MinApplicationUserDTO>(setting);
        setting.KnownUserCount = await _shifts.CountDistinctUsersAsync(ct);
    }

    private static void Apply(ShiftSetting row, SaveShiftSettingCommand model)
    {
        row.DifferenceThreshold = model.DifferenceThreshold;
        row.PayoutApprovalLimit = model.PayoutApprovalLimit;
        row.MaxRecountCount = model.MaxRecountCount;
        row.SharedCashDrawer = model.SharedCashDrawer!.Value;
        row.MaxShiftHours = model.MaxShiftHours;
    }

    private static ShiftSetting Clone(ShiftSetting row) => new()
    {
        DifferenceThreshold = row.DifferenceThreshold, PayoutApprovalLimit = row.PayoutApprovalLimit, MaxRecountCount = row.MaxRecountCount,
        SharedCashDrawer = row.SharedCashDrawer, MaxShiftHours = row.MaxShiftHours,
    };
}
