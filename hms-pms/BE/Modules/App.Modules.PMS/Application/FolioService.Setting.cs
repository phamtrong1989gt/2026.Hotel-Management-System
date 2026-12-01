using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

public partial class FolioService
{
    /// <inheritdoc />
    /// <remarks>[Rule] R-08-10-3: chưa có dòng ⇒ 6 / 100 / tắt, KHÔNG tạo dòng; <c>Version</c> = <c>UpdatedDate ?? CreatedDate</c>. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<FolioSettingDTO>> GetSetting(CancellationToken ct = default)
    {
        try
        {
            var row = await GetSettingRowAsync(false, ct);
            var dto = ToSettingDto(row);
            var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
            dto.HotelName = (await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct))?.Name;
            return APIResponseWith<FolioSettingDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<FolioSettingDTO>(ex); }
    }

    private static FolioSettingDTO ToSettingDto(FolioSetting? row) => row is null
        ? new FolioSettingDTO()
        : new FolioSettingDTO { HasRow = true, MaxPage = row.MaxPage, MaxQuantity = row.MaxQuantity, AllowManualHourPrice = row.AllowManualHourPrice, Version = row.UpdatedDate ?? row.CreatedDate, UpdatedUser = row.UpdatedUser };

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] F-08-10 (R-08-10-2…18): kiểm ba giá trị độc lập giao diện (sai ⇒ từ chối theo ô, không ghi, không lưu theo <c>RequestId</c>) → tra <c>RequestId</c> → TX { so <c>ExpectedUpdatedDate</c> với <c>UpdatedDate ?? CreatedDate</c> (lệch, hoặc chưa có dòng lúc mở mà nay đã có ⇒ ERR-STATE);
    /// giảm <c>MaxPage</c> xuống dưới trang lớn nhất đang có giao dịch hiệu lực ⇒ <c>MAX_PAGE_IN_USE</c> (KHÔNG lưu); chưa có dòng thì tạo, có thì cập nhật cả ba giá trị một lượt; ba giá trị y nguyên ⇒ thành công, KHÔNG nhật ký, KHÔNG đổi <c>UpdatedDate</c> }.
    /// KHÔNG lấy khoá <c>TimeSystem</c> (R-08-10-15). [Side-effect] INSERT / UPDATE <c>FolioSetting</c>, nhật ký MỘT dòng mỗi trường đổi, <c>CommandRequest</c> — một giao dịch.
    /// </remarks>
    public Task<APIResponse<FolioSettingSaveResultDTO>> SaveSetting(SaveFolioSettingCommand model, CancellationToken ct = default)
        => ExecuteAsync<FolioSettingSaveResultDTO>(model.RequestId, () => ValidateSetting(model), timeout => RunSaveSettingAsync(model, timeout, ct), ct);

    private static APIResponse<FolioSettingSaveResultDTO>? ValidateSetting(SaveFolioSettingCommand m)
    {
        if (m.MaxPage is not { } page || page < 1 || page > 99)
            return RejectField<FolioSettingSaveResultDTO>(nameof(m.MaxPage), FolioRules.MsgMaxPageInvalid);
        if (m.MaxQuantity is not { } quantity || quantity < 1 || quantity > 9999.999m || FolioRules.Scale(quantity) > 3)
            return RejectField<FolioSettingSaveResultDTO>(nameof(m.MaxQuantity), FolioRules.MsgMaxQuantityInvalid);
        if (m.AllowManualHourPrice is null)
            return RejectField<FolioSettingSaveResultDTO>(nameof(m.AllowManualHourPrice), "Vui lòng chọn cho nhập tay tiền giờ hay không.");
        return null;
    }

    private async Task<FolioAttempt<FolioSettingSaveResultDTO>> RunSaveSettingAsync(SaveFolioSettingCommand model, TimeSpan timeout, CancellationToken ct)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        await _rowLock.LockSettingAsync(timeout, ct);   // đọc – so – ghi nguyên tử (R-08-10-13)
        var row = await GetSettingRowAsync(true, ct);
        if (row is null ? model.ExpectedUpdatedDate is not null : model.ExpectedUpdatedDate != (row.UpdatedDate ?? row.CreatedDate))
            return FolioAttempt<FolioSettingSaveResultDTO>.State(FolioRules.ReasonSettingChanged, FolioRules.MsgSettingChanged);

        // R-08-10-6: giảm MaxPage xuống thấp hơn trang lớn nhất đang có giao dịch hiệu lực (chưa ở trang 100) của khách sạn ⇒ chặn, KHÔNG lưu theo RequestId.
        var current = row?.MaxPage ?? FolioSetting.DefaultMaxPage;
        var newMax = model.MaxPage!.Value;
        if (newMax < current)
        {
            var top = await _transactions.SearchTopAsync(1, x => x.Page != FolioRules.CancelledPage, q => q.OrderByDescending(x => x.Page), cancellationToken: ct);
            if (top.FirstOrDefault() is { } used && used.Page > newMax)
                return FolioAttempt<FolioSettingSaveResultDTO>.Done(Reject<FolioSettingSaveResultDTO>("MAX_PAGE_IN_USE", $"Không thể giảm xuống {newMax}: khách sạn đang có giao dịch ở trang {used.Page}"));
        }

        var me = _currentUser.UserId;
        var now = AppClock.Now;
        var before = row is null ? new FolioSetting() : new FolioSetting { MaxPage = row.MaxPage, MaxQuantity = row.MaxQuantity, AllowManualHourPrice = row.AllowManualHourPrice };
        var changed = true;
        List<string> lines;
        if (row is null)
        {
            var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
            row = new FolioSetting { HotelId = hotelId, CreatedDate = now, CreatedUser = me };
            Apply(row, model);
            lines = FolioChangeLog.SettingChanged(before, row);
            await _settings.AddAsync(row, ct);
        }
        else
        {
            Apply(row, model);
            lines = FolioChangeLog.SettingChanged(before, row);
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
                lines = [FolioChangeLog.SettingCreatedWithDefaults];
            var id = row.Id.ToString();
            await _logService.AddLogsAsync(lines.Select(x => new LogLine("FolioSetting", id, x)).ToList());
        }

        var result = new FolioSettingSaveResultDTO { ResultCode = CommandRequestGuard.CodeOk, Changed = changed, Setting = ToSettingDto(row) };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return FolioAttempt<FolioSettingSaveResultDTO>.Done(APIResponseWith<FolioSettingSaveResultDTO>.StatusOk(result));
    }

    private static void Apply(FolioSetting row, SaveFolioSettingCommand model)
    {
        row.MaxPage = model.MaxPage!.Value;
        row.MaxQuantity = model.MaxQuantity!.Value;
        row.AllowManualHourPrice = model.AllowManualHourPrice!.Value;
    }
}
