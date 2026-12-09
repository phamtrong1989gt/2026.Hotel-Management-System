using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>Phần THIẾT LẬP của <see cref="EInvoiceProviderService"/>: một hàng mỗi khách sạn, tạo ở lần lưu đầu (R-09-04-27…33, -36).</summary>
public partial class EInvoiceProviderService
{
    private const string MsgSettingConflict = "Thiết lập vừa được người khác lưu, vui lòng tải lại rồi lưu lại.";

    /// <inheritdoc />
    public async Task<APIResponse<EInvoiceSettingDTO>> GetSettingAsync(CancellationToken ct = default)
    {
        try
        {
            var row = await _settings.FirstOrDefaultAsync(x => x.Id > 0, cancellationToken: ct);
            return APIResponseWith<EInvoiceSettingDTO>.StatusOk(ToSettingDto(row));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<EInvoiceSettingDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Mỗi lần lưu: MỘT dòng thao tác + một dòng mỗi ô đổi (lần đầu so với mặc định). Từ chối không lưu theo <c>RequestId</c>.</remarks>
    public async Task<APIResponse<EInvoiceSettingSaveResultDTO>> EditSetting(EditEInvoiceSettingCommand model, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<EInvoiceSettingSaveResultDTO>(requestId);
            if (shape is not null)
                return shape;
            var replay = await EInvoiceResponses.ReplayAsync<EInvoiceSettingSaveResultDTO>(_guard, requestId, MsgSettingConflict, rebuild: null, ct);
            if (replay is not null)
                return replay;

            var invalid = EInvoiceSettingRules.Validate(model, out var values);
            if (invalid is not null)
                return EInvoiceResponses.Reject<EInvoiceSettingSaveResultDTO>(invalid);

            var result = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var saved = await SaveSettingRowAsync(values, ct);
                await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(saved), ct);
                return saved;
            }, cancellationToken: ct);

            return APIResponseWith<EInvoiceSettingSaveResultDTO>.StatusOk(result);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && EInvoiceProviderRules.IsWriteConflict(ex))
        {
            _logger.LogInformation("Xung đột khi lưu thiết lập hoá đơn điện tử — huỷ giao dịch, tra lại RequestId {RequestId}", requestId);
            return await EInvoiceResponses.ReplayAsync<EInvoiceSettingSaveResultDTO>(_guard, requestId, MsgSettingConflict, rebuild: null, ct)
                ?? EInvoiceResponses.Reject<EInvoiceSettingSaveResultDTO>(new EInvoiceInputError(EInvoiceCodes.ErrBusy, MsgSettingConflict));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<EInvoiceSettingSaveResultDTO>(ex); }
    }

    private async Task<EInvoiceSettingSaveResultDTO> SaveSettingRowAsync(EInvoiceSettingValues values, CancellationToken ct)
    {
        var row = await _settings.FirstOrDefaultAsync(x => x.Id > 0, asNoTracking: false, cancellationToken: ct);
        var before = row is null ? EInvoiceSettingValues.Defaults : EInvoiceSettingValues.From(row);
        if (row is null)
        {
            // HotelId do repository có phạm vi đóng dấu (A-83). Id chỉ có sau lần lưu đầu — nhật ký ghi sau, cùng giao dịch.
            row = new EInvoiceSetting { CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId };
            values.ApplyTo(row);
            await _settings.AddAsync(row, ct);
            await _settings.SaveChangesAsync(ct);
        }
        else
        {
            values.ApplyTo(row);
            row.UpdatedDate = AppClock.Now;
            row.UpdatedUser = _currentUser.UserId;
            _settings.Update(row);
        }

        // Tên đối tượng riêng: Id hàng thiết lập không lẫn với Id dòng cấu hình trong cùng controller (R-09-04-36).
        List<string> lines = [EInvoiceSettingRules.SaveOperation, .. EInvoiceSettingRules.Changed(before, values)];
        foreach (var line in lines)
            await _logService.AddLogAsync(nameof(EInvoiceSetting), row.Id, line);
        await _settings.SaveChangesAsync(ct);

        return new EInvoiceSettingSaveResultDTO { Item = ToSettingDto(row), ResultCode = CommandRequestGuard.CodeOk };
    }

    private static EInvoiceSettingDTO ToSettingDto(EInvoiceSetting? row)
    {
        var dto = new EInvoiceSettingDTO { IsDefault = row is null, UpdatedDate = row?.UpdatedDate, UpdatedUser = row?.UpdatedUser };
        Fill(dto, row is null ? EInvoiceSettingValues.Defaults : EInvoiceSettingValues.From(row));
        Fill(dto.Defaults, EInvoiceSettingValues.Defaults);
        return dto;
    }

    private static void Fill(EInvoiceSettingValuesDTO target, EInvoiceSettingValues values)
    {
        target.MaxLinesPerInvoice = values.MaxLinesPerInvoice;
        target.MaxOrdersPerInvoice = values.MaxOrdersPerInvoice;
        target.LateInvoiceWarnDays = values.LateInvoiceWarnDays;
        target.MaxIssueAttempts = values.MaxIssueAttempts;
        target.RetentionYears = values.RetentionYears;
        target.SendBuyerIdToProvider = values.SendBuyerIdToProvider;
    }
}
