using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Persistence;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;
using Microsoft.Extensions.Logging;
using PTCore.Application;

namespace App.Modules.PMS.Application;

/// <summary>Phần ĐỌC của <see cref="EInvoiceProviderService"/>: dùng chiếu không khoá (<see cref="EInvoiceProviderConfigRow"/>) nên KHÔNG giải mã giá trị nào (R-09-04-38).</summary>
public partial class EInvoiceProviderService
{
    private const int DefaultPageSize = 50;
    private const int MaxPageSize = 100;

    /// <inheritdoc />
    public async Task<APIResponse<EInvoiceProviderOverviewDTO>> GetOverviewAsync(CancellationToken ct = default)
    {
        try
        {
            var hotel = await LoadHotelAsync(ct);
            if (hotel is null)
                return APIResponseWith<EInvoiceProviderOverviewDTO>.WithMessage(false, EInvoiceCodes.MsgNotFound);

            var rows = await _configs.GetRowsAsync(ct);
            var now = EInvoiceProviderRules.VietnamNow();
            var effective = rows.Where(x => EInvoiceProviderRules.IsEffective(x.IsActive, x.EffectiveFrom, x.EffectiveTo, now))
                .OrderByDescending(x => x.EffectiveFrom).ThenByDescending(x => x.Id).FirstOrDefault();

            return APIResponseWith<EInvoiceProviderOverviewDTO>.StatusOk(new EInvoiceProviderOverviewDTO
            {
                HotelName = hotel.Name,
                ConfigCount = rows.Count,
                HasEffectiveConfig = effective is not null,
                EffectiveConfigId = effective?.Id,
                EffectiveProviderCode = effective?.ProviderCode,
                IsTestEnvironment = effective is not null && effective.EnvironmentLabel != Domain.EInvoiceEnvironment.That,
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<EInvoiceProviderOverviewDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<List<EInvoiceProviderConfigDTO>>> SearchPagedAsync(EInvoiceProviderSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var pageIndex = Math.Max(command.PageIndex, 1);
            var pageSize = ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize);
            var (rows, total) = await _configs.GetPageAsync(pageIndex, pageSize, ct);
            var counts = await _invoices.CountByProviderConfigAsync(rows.Select(x => x.Id).ToList(), ct);
            var now = EInvoiceProviderRules.VietnamNow();
            var data = rows.Select(row => Fill(new EInvoiceProviderConfigDTO(), row, counts.GetValueOrDefault(row.Id), now)).ToList();
            return APIResponse<List<EInvoiceProviderConfigDTO>>.CreatePaged(data, total, pageSize, pageIndex);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<EInvoiceProviderConfigDTO>>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<EInvoiceProviderConfigDetailDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var detail = await BuildDetailAsync(id, ct);
            return detail is null
                ? APIResponseWith<EInvoiceProviderConfigDetailDTO>.WithMessage(false, EInvoiceCodes.MsgNotFound)
                : APIResponseWith<EInvoiceProviderConfigDetailDTO>.StatusOk(detail);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<EInvoiceProviderConfigDetailDTO>(ex); }
    }

    /// <inheritdoc />
    public APIResponse<List<EInvoiceProviderAdapterDTO>> GetAdapters()
        => APIResponseWith<List<EInvoiceProviderAdapterDTO>>.StatusOk(EInvoiceProviderAdapters.Catalog.Select(adapter => new EInvoiceProviderAdapterDTO
        {
            ProviderCode = adapter.ProviderCode,
            RequiresUsername = adapter.RequiresUsername,
            RequiresSecret = adapter.RequiresSecret,
            SupportsConnectionTest = adapter.SupportsConnectionTest,
            TaxRateTypes = adapter.TaxRateTypes.ToList(),
            Keys = adapter.Keys.Select(x => new EInvoiceProviderAdapterKeyDTO { KeyName = x.KeyName, IsRequired = x.IsRequired, DataType = x.DataType, DefaultValue = x.DefaultValue }).ToList(),
            Capabilities = adapter.Capabilities
                .Select(x => new EInvoiceProviderCapabilityDTO { Code = x.Code, Name = x.Name, IsSupported = x.IsSupported, Description = x.Description, Evidence = x.Evidence }).ToList(),
        }).ToList());

    /// <summary>Hàm làm gì: dựng chi tiết một dòng (không khoá). Tham số: <paramref name="id"/> — Id; <paramref name="ct"/> — token huỷ. Trả về: chi tiết hoặc null khi không còn; khách sạn khác ⇒ ném 403. Tác dụng phụ: đọc.</summary>
    /// <param name="id">Id.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chi tiết hoặc null.</returns>
    private async Task<EInvoiceProviderConfigDetailDTO?> BuildDetailAsync(int id, CancellationToken ct)
    {
        var row = await _configs.GetRowAsync(id, ct);
        if (row is null)
            return null;

        var used = (await _invoices.CountByProviderConfigAsync([id], ct)).GetValueOrDefault(id);
        var states = (await _values.GetKeyStatesAsync(id, ct)).ToDictionary(x => x.KeyName, x => x.IsSet, StringComparer.Ordinal);
        var adapter = EInvoiceProviderAdapters.Find(row.ProviderCode);
        var detail = Fill(new EInvoiceProviderConfigDetailDTO(), row, used, EInvoiceProviderRules.VietnamNow());
        detail.RequiresUsername = adapter?.RequiresUsername ?? false;
        detail.RequiresSecret = adapter?.RequiresSecret ?? false;
        detail.Keys = (adapter?.Keys ?? []).Select(declaration =>
        {
            var isSet = states.GetValueOrDefault(declaration.KeyName);
            var locked = used > 0 && declaration.KeyName == EInvoiceProviderAdapters.AccountTaxCodeKey;
            return new EInvoiceProviderKeyDTO
            {
                KeyName = declaration.KeyName, IsRequired = declaration.IsRequired, DefaultValue = declaration.DefaultValue,
                IsSet = isSet, IsLocked = locked, CanClear = isSet && !declaration.IsRequired && !locked,
            };
        }).ToList();
        if (used > 0)
        {
            detail.LockedFields = ["ProviderCode", "TemplateNo", "SeriesSymbol", "EffectiveFrom"];
            if (detail.Keys.Any(x => x.IsLocked))
                detail.LockedFields.Add(EInvoiceProviderAdapters.AccountTaxCodeKey);
        }
        return detail;
    }

    private static TDto Fill<TDto>(TDto dto, EInvoiceProviderConfigRow row, int usedCount, DateTime now) where TDto : EInvoiceProviderConfigDTO
    {
        dto.Id = row.Id;
        dto.ProviderCode = row.ProviderCode;
        dto.TemplateNo = row.TemplateNo;
        dto.SeriesSymbol = row.SeriesSymbol;
        dto.ApiEndpoint = row.ApiEndpoint;
        dto.ApiUsername = row.ApiUsername;
        dto.HasApiSecret = row.HasApiSecret;
        dto.EnvironmentLabel = row.EnvironmentLabel;
        dto.IsActive = row.IsActive;
        dto.IsEffective = EInvoiceProviderRules.IsEffective(row.IsActive, row.EffectiveFrom, row.EffectiveTo, now);
        dto.EffectiveFrom = row.EffectiveFrom;
        dto.EffectiveTo = row.EffectiveTo;
        dto.UsedCount = usedCount;
        dto.HasAdapter = EInvoiceProviderAdapters.Find(row.ProviderCode) is not null;
        dto.CreatedDate = row.CreatedDate;
        dto.UpdatedDate = row.UpdatedDate;
        return dto;
    }
}
