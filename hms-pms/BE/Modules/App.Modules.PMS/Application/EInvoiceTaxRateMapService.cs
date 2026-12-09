using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;
using Result = App.Modules.PMS.Application.DTO.EInvoiceTaxRateMapSaveResultDTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="IEInvoiceTaxRateMapService"/> (F-09-05). Mọi đọc / ghi đi qua repository CÓ PHẠM VI khách sạn (H1). Mỗi lệnh ghi: hình dạng <c>RequestId</c> → tra <c>RequestId</c> → kiểm → MỘT giao dịch dòng + nhật ký + <c>CommandRequest</c> <c>OK</c> (R-09-05-19, -20).
/// </summary>
public class EInvoiceTaxRateMapService : IEInvoiceTaxRateMapService
{
    private const int SeedAttempts = 3;

    private readonly ILogger _logger;
    private readonly IEInvoiceTaxRateMapRepository _repository;
    private readonly ITransactionRepository _transactions;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;
    private readonly CommandRequestGuard _guard;

    /// <summary>Hàm làm gì: khởi tạo dịch vụ. Tham số: repository ánh xạ / giao dịch tiền (chỉ đọc) / khách sạn / <c>CommandRequest</c>, ngữ cảnh khách sạn, nhật ký, người dùng, giao dịch. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logger">Log.</param>
    /// <param name="repository">Ánh xạ.</param>
    /// <param name="transactions">Giao dịch tiền (chỉ đọc).</param>
    /// <param name="hotels">Khách sạn (chỉ đọc).</param>
    /// <param name="requests">Khoá chống gửi trùng.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="logService">Nhật ký.</param>
    /// <param name="currentUser">Người dùng.</param>
    /// <param name="transaction">Giao dịch.</param>
    public EInvoiceTaxRateMapService(
        ILogger<EInvoiceTaxRateMapService> logger,
        IEInvoiceTaxRateMapRepository repository,
        ITransactionRepository transactions,
        IHotelRepository hotels,
        ICommandRequestRepository requests,
        IHotelContext hotelContext,
        ILogService logService,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction)
    {
        _logger = logger;
        _repository = repository;
        _transactions = transactions;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _logService = logService;
        _currentUser = currentUser;
        _transaction = transaction;
        _guard = new CommandRequestGuard(requests, transaction, logger);
    }

    /// <inheritdoc />
    public async Task<APIResponse<EInvoiceTaxRateMapOverviewDTO>> GetOverviewAsync(CancellationToken ct = default)
    {
        try
        {
            var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
            var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
            if (hotel is null)
                return APIResponseWith<EInvoiceTaxRateMapOverviewDTO>.WithMessage(false, EInvoiceCodes.MsgNotFound);

            var rows = (await _repository.GetAllAsync(ct)).OrderBy(x => x.TaxRate).ThenBy(x => x.Id).ToList();
            var mapped = rows.Select(x => x.TaxRate).ToHashSet();
            var counts = await _transactions.CountRevenueByTaxRateAsync(ct);
            return APIResponseWith<EInvoiceTaxRateMapOverviewDTO>.StatusOk(new EInvoiceTaxRateMapOverviewDTO
            {
                HotelName = hotel.Name,
                Items = rows.Select(ToDto).ToList(),
                Unmapped = counts.Where(x => !mapped.Contains(x.Key)).OrderBy(x => x.Key).Select(x =>
                {
                    var allowed = EInvoiceTaxRateRules.AllowedTypes(x.Key);
                    return new EInvoiceUnmappedTaxRateDTO { TaxRate = x.Key, TransactionCount = x.Value, CanMap = allowed.Count > 0, AllowedTypes = allowed };
                }).ToList(),
                CanSeedDefault = EInvoiceTaxRateRules.Defaults.Any(x => !mapped.Contains(x.Rate)),
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<EInvoiceTaxRateMapOverviewDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<EInvoiceTaxRateMapDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var row = await _repository.GetByIdAsync(id, cancellationToken: ct);
            return row is null
                ? APIResponseWith<EInvoiceTaxRateMapDTO>.WithMessage(false, EInvoiceCodes.MsgNotFound)
                : APIResponseWith<EInvoiceTaxRateMapDTO>.StatusOk(ToDto(row));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<EInvoiceTaxRateMapDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Thứ tự: bắt buộc → miền mức → miền loại → trùng mức → cặp (R-09-05-3…7). Hai người thêm cùng mức: chỉ mục duy nhất chặn bên sau ⇒ cùng câu «Mức thuế đã được ánh xạ».</remarks>
    public async Task<APIResponse<Result>> CreateEInvoiceTaxRateMap(CreateEInvoiceTaxRateMapCommand model, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        var rate = model.TaxRate ?? 0m;
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<Result>(requestId);
            if (shape is not null)
                return shape;
            var replay = await ReplayAsync(requestId, ct);
            if (replay is not null)
                return replay;

            if (model.TaxRate is null)
                return Reject(EInvoiceCodes.Required, "Mức thuế không được để trống", nameof(model.TaxRate));
            if (model.TaxRateType is not { } type)
                return Reject(EInvoiceCodes.Required, "Loại thuế suất không được để trống", nameof(model.TaxRateType));
            if (!EInvoiceTaxRateRules.IsValidRate(rate))
                return Reject(EInvoiceCodes.TaxRateInvalid, EInvoiceTaxRateRules.MsgRateInvalid, nameof(model.TaxRate));
            if (!Enum.IsDefined(type))
                return Reject(EInvoiceCodes.TaxRateTypeInvalid, EInvoiceTaxRateRules.MsgTypeInvalid, nameof(model.TaxRateType));

            var response = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                // Bảng tối đa bốn dòng (R-09-05-17): so mức trong bộ nhớ, không phụ thuộc cách CSDL so số thập phân.
                if ((await _repository.GetAllAsync(ct)).Any(x => x.TaxRate == rate))
                    return Duplicate();
                if (!EInvoiceTaxRateRules.IsValidPair(rate, type))
                    return Reject(EInvoiceCodes.PairMismatch, EInvoiceTaxRateRules.PairMismatch(rate, type), nameof(model.TaxRateType));

                var row = NewRow(rate, type);
                await _repository.AddAsync(row, ct);
                await _repository.SaveChangesAsync(ct);
                await _logService.AddLogAsync(row.Id, EInvoiceTaxRateRules.CreatedLine(rate, type));
                await _repository.SaveChangesAsync(ct);
                return await StoreAsync(requestId, new Result { Id = row.Id, Item = ToDto(row) }, ct);
            }, cancellationToken: ct);
            return await EInvoiceResponses.UnlessReplayedAsync(response, () => ReplayAsync(requestId, ct));
        }
        catch (Exception ex) when (ex is not OperationCanceledException && EInvoiceProviderRules.IsWriteConflict(ex))
        {
            var again = await ReplayAsync(requestId, ct);
            if (again is not null)
                return again;
            return await _repository.AnyAsync(x => x.TaxRate == rate, ct) ? Duplicate() : Busy(requestId);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<Result>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Thứ tự: hình dạng <c>RequestId</c> → tra <c>RequestId</c> → loại bắt buộc → mốc bắt buộc → TRONG giao dịch: NOT_FOUND / 403 → mốc <c>ExpectedUpdatedDate</c> lệch ⇒ ERR-STATE
    /// (A-145 — dev chốt; lưu theo <c>RequestId</c>, <c>Field = ExpectedUpdatedDate</c>) → mức bất biến → miền loại → cặp.
    /// Không đổi gì ⇒ trả OK, không ghi dòng, nhật ký hay <c>CommandRequest</c> [AI-PROPOSED] (R-09-05-22 ghi một dòng cho trường ĐỔI).
    /// <c>UpdatedDate</c> là concurrency token: ghi chen giữa lúc nạp và lúc lưu ⇒ đọc lại: còn ⇒ ERR-STATE, mất ⇒ NOT_FOUND.
    /// </remarks>
    public async Task<APIResponse<Result>> Edit(EditEInvoiceTaxRateMapCommand model, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<Result>(requestId);
            if (shape is not null)
                return shape;
            var replay = await ReplayAsync(requestId, ct);
            if (replay is not null)
                return replay;
            if (model.TaxRateType is not { } type)
                return Reject(EInvoiceCodes.Required, "Loại thuế suất không được để trống", nameof(model.TaxRateType));
            // Chốt thứ hai sau [Required] của lệnh (gọi dịch vụ không qua MVC): thiếu mốc ⇒ từ chối, không ghi.
            if (model.ExpectedUpdatedDate is not { } expected)
                return Reject(EInvoiceCodes.Required, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);

            var response = await _transaction.ExecuteInTransactionAsync<APIResponse<Result>?>(async () =>
            {
                var row = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);
                if (row is null)
                    return NotFound();
                // [Guard] Khoá lạc quan (A-145): người khác đã sửa dòng sau lúc mở hộp ⇒ null ⇒ ERR-STATE ở giao dịch riêng (không ghi đè loại thuế suất lặng lẽ).
                if (!CatalogEditStamp.Matches(row.UpdatedDate, row.CreatedDate, expected))
                    return null;
                if (model.TaxRate is { } sent && sent != row.TaxRate)
                    return Reject(EInvoiceCodes.TaxRateImmutable, EInvoiceTaxRateRules.MsgImmutable, nameof(model.TaxRate));
                if (!Enum.IsDefined(type))
                    return Reject(EInvoiceCodes.TaxRateTypeInvalid, EInvoiceTaxRateRules.MsgTypeInvalid, nameof(model.TaxRateType));
                if (!EInvoiceTaxRateRules.IsValidPair(row.TaxRate, type))
                    return Reject(EInvoiceCodes.PairMismatch, EInvoiceTaxRateRules.PairMismatch(row.TaxRate, type), nameof(model.TaxRateType));
                if (row.TaxRateType == type)
                    return APIResponseWith<Result>.StatusOk(new Result { Id = row.Id, Item = ToDto(row), ResultCode = CommandRequestGuard.CodeOk });

                var line = EInvoiceTaxRateRules.ChangedLine(row.TaxRateType, type);
                row.TaxRateType = type;
                row.UpdatedDate = CatalogEditStamp.Next(row.UpdatedDate, row.CreatedDate);   // mốc luôn tăng (A-145)
                row.UpdatedUser = _currentUser.UserId;
                await _logService.AddLogAsync(row.Id, line);
                await _repository.SaveChangesAsync(ct);
                return await StoreAsync(requestId, new Result { Id = row.Id, Item = ToDto(row) }, ct);
            }, cancellationToken: ct);
            if (response is null)
                return await ReplayAsync(requestId, ct) ?? await StaleAsync(requestId, ct);
            return await EInvoiceResponses.UnlessReplayedAsync(response, () => ReplayAsync(requestId, ct));
        }
        catch (DbUpdateConcurrencyException)
        {
            // UPDATE ... WHERE UpdatedDate = <mốc đã nạp> chạm 0 dòng: người khác sửa (dòng CÒN ⇒ ERR-STATE) hoặc xoá (dòng MẤT ⇒ NOT_FOUND) giữa lúc nạp và lúc lưu — đọc lại để phân biệt (A-145).
            return await ReplayAsync(requestId, ct) ?? await StaleOrGoneAsync(model.Id, requestId, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && EInvoiceProviderRules.IsWriteConflict(ex))
        {
            return await ReplayAsync(requestId, ct) ?? Busy(requestId);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<Result>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<Result>> Delete(int id, string? requestId, CancellationToken ct = default)
    {
        var code = CommandRequestGuard.Normalize(requestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<Result>(code);
            if (shape is not null)
                return shape;
            var replay = await ReplayAsync(code, ct);
            if (replay is not null)
                return replay;

            var response = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var row = await _repository.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);
                if (row is null)
                    return NotFound();
                await _logService.AddLogAsync(row.Id, EInvoiceTaxRateRules.DeletedLine(row.TaxRate, row.TaxRateType));
                _repository.Delete(row);
                await _repository.SaveChangesAsync(ct);
                return await StoreAsync(code, new Result { Id = id }, ct);
            }, cancellationToken: ct);
            return await EInvoiceResponses.UnlessReplayedAsync(response, () => ReplayAsync(code, ct));
        }
        catch (DbUpdateConcurrencyException)
        {
            // DELETE ... WHERE UpdatedDate = <mốc đã nạp> chạm 0 dòng: người khác vừa SỬA (dòng CÒN ⇒ ERR-STATE, không xoá bản người khác vừa đổi) hoặc vừa XOÁ (⇒ NOT_FOUND) — đọc lại (A-145).
            return await ReplayAsync(code, ct) ?? await StaleOrGoneAsync(id, code, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && EInvoiceProviderRules.IsWriteConflict(ex))
        {
            return await ReplayAsync(code, ct) ?? Busy(code);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<Result>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Chạy lại được: vỡ chỉ mục duy nhất vì người khác vừa thêm ⇒ đọc lại trong giao dịch mới và bỏ qua mức đó (R-09-05-10); không còn mức nào ⇒ không ghi gì.</remarks>
    public async Task<APIResponse<Result>> SeedDefault(SeedDefaultEInvoiceTaxRateMapCommand model, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<Result>(requestId);
            if (shape is not null)
                return shape;

            for (var attempt = 1; attempt <= SeedAttempts; attempt++)
            {
                var replay = await ReplayAsync(requestId, ct);
                if (replay is not null)
                    return replay;
                try
                {
                    return await _transaction.ExecuteInTransactionAsync(() => SeedMissingAsync(requestId, ct), cancellationToken: ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException && EInvoiceProviderRules.IsWriteConflict(ex))
                {
                    _logger.LogInformation("Xung đột khi thêm ba mức phổ biến (lần {Attempt}) — đọc lại, RequestId {RequestId}", attempt, requestId);
                }
            }
            return await ReplayAsync(requestId, ct) ?? Busy(requestId);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<Result>(ex); }
    }

    private async Task<APIResponse<Result>> SeedMissingAsync(string requestId, CancellationToken ct)
    {
        var existing = (await _repository.GetAllAsync(ct)).Select(x => x.TaxRate).ToHashSet();
        var missing = EInvoiceTaxRateRules.Defaults.Where(x => !existing.Contains(x.Rate)).ToList();
        var skipped = EInvoiceTaxRateRules.Defaults.Where(x => existing.Contains(x.Rate)).Select(x => x.Rate).ToList();
        var added = missing.Select(x => x.Rate).ToList();
        var result = new Result { AddedRates = added, SkippedRates = skipped, Notice = EInvoiceTaxRateRules.SeedNotice(added, skipped), ResultCode = CommandRequestGuard.CodeOk };
        if (missing.Count == 0)
            return APIResponseWith<Result>.StatusOk(result, result.Notice);

        var rows = missing.Select(x => NewRow(x.Rate, x.Type)).ToList();
        foreach (var row in rows)
            await _repository.AddAsync(row, ct);
        await _repository.SaveChangesAsync(ct);
        foreach (var row in rows)
            await _logService.AddLogAsync(row.Id, EInvoiceTaxRateRules.SeededLine(row.TaxRate, row.TaxRateType));
        await _repository.SaveChangesAsync(ct);
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return APIResponseWith<Result>.StatusOk(result, result.Notice);
    }

    private EInvoiceTaxRateMap NewRow(decimal rate, ETaxRateType type)
        => new() { TaxRate = rate, TaxRateType = type, CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId };

    private async Task<APIResponse<Result>> StoreAsync(string requestId, Result result, CancellationToken ct)
    {
        result.ResultCode = CommandRequestGuard.CodeOk;
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return APIResponseWith<Result>.StatusOk(result);
    }

    // Kết quả cũ lưu đủ trong ResultJson (dữ liệu ánh xạ không bí mật) — không cần dựng lại.
    private Task<APIResponse<Result>?> ReplayAsync(string requestId, CancellationToken ct)
        => EInvoiceResponses.ReplayAsync<Result>(_guard, requestId, EInvoiceTaxRateRules.MsgBusy, rebuild: null, ct);

    private static APIResponse<Result> Reject(string code, string message, string? field = null)
        => EInvoiceResponses.Reject<Result>(new EInvoiceInputError(code, message, field));

    private static APIResponse<Result> Duplicate() => Reject(EInvoiceCodes.DuplicateTaxRate, EInvoiceTaxRateRules.MsgDuplicate, "TaxRate");

    private static APIResponse<Result> NotFound() => Reject(EInvoiceCodes.NotFound, EInvoiceCodes.MsgNotFound);

    /// <summary>ERR-STATE «đã được người khác thay đổi» LƯU theo <c>RequestId</c> (giao dịch riêng — <c>CommandRequestGuard</c>); phong bì mới gắn <c>Field = ExpectedUpdatedDate</c> để hộp nạp lại dòng (A-145).</summary>
    private async Task<APIResponse<Result>> StaleAsync(string requestId, CancellationToken ct)
    {
        _logger.LogInformation("Ánh xạ mức thuế đã đổi so với lúc mở hộp — trả ERR-STATE, RequestId {RequestId}", requestId);
        var response = await _guard.RejectStateAsync<Result>(requestId, EInvoiceTaxRateRules.ReasonStale, CatalogEditStamp.StateChangedMessage, ct);
        if (!response.Status && response.Data?.ResultCode == CommandRequestGuard.CodeErrState)
            response.Field = CatalogEditStamp.Field;
        return response;
    }

    /// <summary>Sau <c>DbUpdateConcurrencyException</c> (giao dịch đã rollback): dòng còn ⇒ ERR-STATE; mất ⇒ NOT_FOUND.</summary>
    private async Task<APIResponse<Result>> StaleOrGoneAsync(int id, string requestId, CancellationToken ct)
        => await _repository.AnyAsync(x => x.Id == id, ct) ? await StaleAsync(requestId, ct) : NotFound();

    private APIResponse<Result> Busy(string requestId)
    {
        _logger.LogInformation("Xung đột khi ghi ánh xạ mức thuế, RequestId {RequestId}", requestId);
        return Reject(EInvoiceCodes.ErrBusy, EInvoiceTaxRateRules.MsgBusy);
    }

    private static EInvoiceTaxRateMapDTO ToDto(EInvoiceTaxRateMap row)
        => new() { Id = row.Id, TaxRate = row.TaxRate, TaxRateType = row.TaxRateType, CreatedDate = row.CreatedDate, UpdatedDate = row.UpdatedDate };
}
