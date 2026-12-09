using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>Phần ĐẶT NGƯỠNG CF-21 của <see cref="StockCountService"/> (F-12-06 R-12-06-26…30; quyền <c>StockSetting/Edit</c> — DEV CHỐT 6, A-132). Bảng <c>StockSetting</c> do #38 dựng model + repository.</summary>
public partial class StockCountService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Bật ⇒ số nguyên ≥ 0, ≤ 13 chữ số; tắt ⇒ lưu trống (không phiếu nào cần duyệt — CR-07); MỘT dòng mỗi khách sạn (chưa có ⇒ tạo); phiếu đã gửi giữ ThresholdAtSubmit (R-12-06-28).
    /// [Side-effect] INSERT / UPDATE một dòng StockSetting + nhật ký «CountApprovalThreshold: cũ → mới» + CommandRequest OK trong MỘT giao dịch.
    /// </remarks>
    public async Task<APIResponse<StockCountSettingResultDTO>> SetThreshold(SetStockCountThresholdCommand model, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<StockCountSettingResultDTO>(requestId);
            if (shape is not null)
                return shape;
            var replay = await _guard.ReplayAsync<StockCountSettingResultDTO>(requestId, StockCountRules.MsgStateFallback, null, ct);
            if (replay is not null)
                return replay;
            if (model.UseThreshold is not { } use)
                return APIResponseWith<StockCountSettingResultDTO>.WithMessage(false, "Thiếu trạng thái công tắc Dùng ngưỡng duyệt.", nameof(model.UseThreshold));
            decimal? value = null;
            if (use)
            {
                var error = StockCountRules.CheckThreshold(model.Threshold);
                if (error is not null)
                    return APIResponseWith<StockCountSettingResultDTO>.WithMessage(false, error, nameof(model.Threshold));
                value = model.Threshold;
            }

            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var setting = await _settings.FirstOrDefaultAsync(x => true, asNoTracking: false, cancellationToken: ct);
                var old = setting?.CountApprovalThreshold;
                var created = setting is null;
                if (setting is null)
                {
                    setting = new StockSetting { CountApprovalThreshold = value, CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId };
                    await _settings.AddAsync(setting, ct);
                }
                else if (old != value)
                {
                    setting.CountApprovalThreshold = value;
                    setting.UpdatedDate = AppClock.Now;
                    setting.UpdatedUser = _currentUser.UserId;
                }

                await _settings.SaveChangesAsync(ct);
                if (created || old != value)
                    await _logService.AddLogAsync(nameof(StockSetting), setting.Id, $"Ngưỡng duyệt kiểm kê (CF-21) — CountApprovalThreshold: {Money(old)} → {Money(value)}");

                var result = new StockCountSettingResultDTO { Threshold = value, Reminder = value is null ? null : StockCountRules.MsgSecondPersonReminder };
                await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
                return APIResponseWith<StockCountSettingResultDTO>.StatusOk(result);
            }, IsolationLevel.ReadCommitted, ct);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            return APIResponseWith<StockCountSettingResultDTO>.WithMessage(false, ResponseMessages.NotFound);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // Hai lần đặt song song: cùng RequestId ⇒ phát lại; khác RequestId (UX_StockSetting_HotelId) ⇒ báo tải lại.
            var replay = await _guard.ReplayAsync<StockCountSettingResultDTO>(requestId, StockCountRules.MsgStateFallback, null, ct);
            return replay ?? APIResponseWith<StockCountSettingResultDTO>.WithMessage(false, StockRules.MsgStateFallback);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockCountSettingResultDTO>(ex); }
    }

    /// <summary>Ngưỡng trong nhật ký («—» khi trống).</summary>
    private static string Money(decimal? value) => value is { } v ? StockTransferRules.FormatQuantity(v) + " đồng" : ChangeLogText.Empty;
}
