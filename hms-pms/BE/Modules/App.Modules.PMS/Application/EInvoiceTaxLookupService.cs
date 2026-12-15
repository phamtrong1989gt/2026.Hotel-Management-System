using System.Text.Json;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;
using PTCore.Persistence.Base.Validators;
using Rules = App.Modules.PMS.Application.EInvoiceTaxLookupRules;
using SourceResponse = PTCore.Domain.Core.APIResponse<App.Modules.PMS.Application.DTO.EInvoiceTaxLookupSourceDTO>;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="IEInvoiceTaxLookupService"/> (quyết định EInvoice #41). Bảng nguồn dùng chung mọi khách sạn. Giá trị khoá gửi kèm mã hoá khi lưu,
/// không trả về client, không vào nhật ký hay log; chỉ máy chủ gọi nguồn (<see cref="IEInvoiceTaxLookupHttp"/>).
/// </summary>
public sealed class EInvoiceTaxLookupService : IEInvoiceTaxLookupService
{
    // Tên / địa chỉ / email lấy từ nguồn ngoài cắt về ĐÚNG trần của ô người mua (EInvoiceBuyerInput: tên 200, địa chỉ 500, email 100).
    private const int NameMax = 200;
    private const int AddressMax = 500;
    private const int StatusMax = 200;
    private const int EmailMax = 100;
    private const int RawTextMax = 2000;

    private readonly ILogger _logger;
    private readonly IEInvoiceTaxLookupSourceRepository _sources;
    private readonly IEInvoiceTaxLookupHttp _http;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;

    /// <summary>Thời gian tối đa cho CẢ vòng các nguồn của một lần tra cứu (mặc định <see cref="Rules.LookupTotalSeconds"/> giây); chỉ kiểm thử đặt khác.</summary>
    public TimeSpan LookupBudget { get; init; } = TimeSpan.FromSeconds(Rules.LookupTotalSeconds);

    public EInvoiceTaxLookupService(
        ILogger<EInvoiceTaxLookupService> logger,
        IEInvoiceTaxLookupSourceRepository sources,
        IEInvoiceTaxLookupHttp http,
        ILogService logService,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction)
    {
        _logger = logger;
        _sources = sources;
        _http = http;
        _logService = logService;
        _currentUser = currentUser;
        _transaction = transaction;
    }

    /// <inheritdoc />
    public async Task<APIResponse<List<EInvoiceTaxLookupSourceDTO>>> GetSourcesAsync(CancellationToken ct)
    {
        try
        {
            var rows = await _sources.ListWithoutHeadersAsync(ct);
            return APIResponseWith<List<EInvoiceTaxLookupSourceDTO>>.StatusOk(rows.Select(x => ToDto(x, [], false)).ToList());
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<EInvoiceTaxLookupSourceDTO>>(ex); }
    }

    /// <inheritdoc />
    public async Task<SourceResponse> GetSourceAsync(int id, CancellationToken ct)
    {
        try
        {
            var (row, unreadable) = await LoadAsync(id, tracking: false, ct);
            if (row is null)
                return Fail(Rules.MsgSourceNotFound);
            return APIResponseWith<EInvoiceTaxLookupSourceDTO>.StatusOk(ToDto(row, unreadable ? [] : Rules.ParseHeaders(row.Headers), unreadable));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<EInvoiceTaxLookupSourceDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<SourceResponse> CreateAsync(CreateEInvoiceTaxLookupSourceCommand model, CancellationToken ct)
    {
        try
        {
            var invalid = CheckConfig(model.Method, model.Url, model.Body);
            if (invalid is not null)
                return Fail(invalid.Value.Message, invalid.Value.Field);
            var (headers, json, headerError) = BuildHeaders(model.Headers, []);
            if (headerError is not null)
                return Fail(headerError, Rules.FieldHeaders);

            var name = model.Name.Trim();
            var duplicate = await DuplicateValidator.ValidateFields<EInvoiceTaxLookupSource>(_sources, (x => x.Name, name, "Tên nguồn", null));
            if (duplicate is not null)
                return Fail(duplicate.Message, duplicate.Field);

            var now = AppClock.Now;
            // Kết quả «Gọi thử» KHÔNG nhận từ máy khách: chỉ máy chủ ghi, từ một lần gọi thử thật trên nguồn đã lưu (TestAsync).
            var row = new EInvoiceTaxLookupSource { Headers = json, CreatedDate = now, CreatedUser = _currentUser.UserId };
            Apply(row, model, name);

            // Khoá chỉ có sau lần lưu đầu ⇒ bản ghi + nhật ký trong một giao dịch; ĐẾM trần nguồn cũng trong giao dịch đó (không đếm ngoài rồi mới ghi).
            var tooMany = false;
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                if (await _sources.CountAsync(x => x.Id > 0, ct) >= Rules.MaxSources)
                {
                    tooMany = true;
                    return;
                }

                await _sources.AddAsync(row, ct);
                await _sources.SaveChangesAsync(ct);
                await LogAsync(row.Id, $"Thêm nguồn tra cứu mã số thuế {ChangeLogText.Quote(row.Name, 100)}: thứ tự {row.SortOrder}, {MethodText(row.Method)}, máy chủ {HostOf(row.Url)}, {ActiveText(row.IsActive)}");
                if (headers!.Count > 0)
                    await LogAsync(row.Id, $"Khoá gửi kèm (không ghi giá trị): {string.Join(", ", headers.Select(x => x.Name))}");
            }, cancellationToken: ct);
            if (tooMany)
                return Fail(Rules.MsgTooManySources);

            return APIResponseWith<EInvoiceTaxLookupSourceDTO>.StatusOk(ToDto(row, headers!, false));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<EInvoiceTaxLookupSourceDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<SourceResponse> EditAsync(EditEInvoiceTaxLookupSourceCommand model, CancellationToken ct)
    {
        try
        {
            var invalid = CheckConfig(model.Method, model.Url, model.Body);
            if (invalid is not null)
                return Fail(invalid.Value.Message, invalid.Value.Field);
            if (model.ExpectedUpdatedDate is not { } expected)
                return Fail(CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);

            var (row, unreadable) = await LoadAsync(model.Id, tracking: true, ct);
            if (row is null)
                return Fail(Rules.MsgSourceNotFound);
            if (!CatalogEditStamp.Matches(row.UpdatedDate, row.CreatedDate, expected))
                return Fail(CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field);

            var stored = unreadable ? [] : Rules.ParseHeaders(row.Headers);
            // Khoá đã lưu chỉ được giữ khi lời gọi KHÔNG đổi (cách gọi + địa chỉ + nội dung gửi): đổi bất kỳ chỗ nào — kể cả đường dẫn — phải nhập lại,
            // kẻo khoá bị gửi tới nơi / kiểu gọi mà người cấu hình chưa từng duyệt cùng khoá đó.
            var sameCall = Rules.SameCall(row.Method, row.Url, row.Body, model.Method, model.Url, model.Body);
            var (headers, json, headerError) = BuildHeaders(model.Headers, sameCall ? stored : [], RetypeFormat(sameCall, row.Url, model.Url));
            if (headerError is not null)
                return Fail(headerError, Rules.FieldHeaders);

            var name = model.Name.Trim();
            var duplicate = await DuplicateValidator.ValidateFields<EInvoiceTaxLookupSource>(_sources, (x => x.Name, name, "Tên nguồn", model.Id));
            if (duplicate is not null)
                return Fail(duplicate.Message, duplicate.Field);

            var headersChanged = unreadable || !stored.SequenceEqual(headers!);
            var callChanged = headersChanged || !sameCall;
            var lines = ChangeLines(row, model, name, headersChanged, headers!);
            if (lines.Count == 0)
                return APIResponseWith<EInvoiceTaxLookupSourceDTO>.StatusOk(ToDto(row, headers!, false));

            var stamp = CatalogEditStamp.Next(row.UpdatedDate, row.CreatedDate);
            Apply(row, model, name);
            if (callChanged)
            {
                // Lời gọi đã đổi ⇒ kết quả gọi thử cũ không còn đúng; chỉ một lần gọi thử mới trên nguồn đã lưu mới ghi lại (TestAsync).
                row.LastTestOk = null;
                row.LastTestAt = null;
            }

            row.UpdatedDate = stamp;
            row.UpdatedUser = _currentUser.UserId;
            if (unreadable)
                _sources.OverwriteHeaders(row, json);
            else if (headersChanged)
                row.Headers = json;

            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                foreach (var line in lines)
                    await LogAsync(row.Id, line);
                await _sources.SaveChangesAsync(ct);
            }, cancellationToken: ct);

            return APIResponseWith<EInvoiceTaxLookupSourceDTO>.StatusOk(ToDto(row, headers!, false));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<EInvoiceTaxLookupSourceDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<bool>> DeleteAsync(int id, CancellationToken ct)
    {
        try
        {
            var row = await _sources.LoadForOverwriteAsync(id, ct);
            if (row is null)
                return APIResponseWith<bool>.WithMessage(false, Rules.MsgSourceNotFound);

            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                await LogAsync(row.Id, $"Xoá nguồn tra cứu mã số thuế {ChangeLogText.Quote(row.Name, 100)} (máy chủ {HostOf(row.Url)})");
                _sources.Delete(row);
                await _sources.SaveChangesAsync(ct);
            }, cancellationToken: ct);

            return APIResponseWith<bool>.StatusOk(true);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<bool>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<EInvoiceTaxLookupTestDTO>> TestAsync(TestEInvoiceTaxLookupCommand model, CancellationToken ct)
    {
        try
        {
            var invalid = CheckConfig(model.Method, model.Url, model.Body);
            if (invalid is not null)
                return APIResponseWith<EInvoiceTaxLookupTestDTO>.WithMessage(false, invalid.Value.Message, invalid.Value.Field);
            var taxCode = Rules.NormalizeTaxCode(model.TaxCode);
            var codeError = Rules.CheckTaxCode(taxCode);
            if (codeError is not null)
                return APIResponseWith<EInvoiceTaxLookupTestDTO>.WithMessage(false, codeError, Rules.FieldTaxCode);

            // Khoá đã lưu chỉ dùng lại khi lời gọi KHÔNG đổi so với bản đã lưu (cách gọi + địa chỉ + nội dung gửi); đổi bất kỳ chỗ nào ⇒ nhập lại giá trị khoá.
            IReadOnlyList<EInvoiceTaxLookupHeader> stored = [];
            EInvoiceTaxLookupSource? saved = null;
            var sameCall = false;
            var retype = Rules.MsgHeaderRetype;
            if (model.Id is > 0)
            {
                var (row, unreadable) = await LoadAsync(model.Id.Value, tracking: true, ct);
                if (row is not null && !unreadable)
                {
                    saved = row;
                    sameCall = Rules.SameCall(row.Method, row.Url, row.Body, model.Method, model.Url, model.Body);
                    stored = sameCall ? Rules.ParseHeaders(row.Headers) : [];
                    retype = RetypeFormat(sameCall, row.Url, model.Url);
                }
            }

            var (headers, _, headerError) = BuildHeaders(model.Headers, stored, retype);
            if (headerError is not null)
                return APIResponseWith<EInvoiceTaxLookupTestDTO>.WithMessage(false, headerError, Rules.FieldHeaders);

            var host = HostOf(model.Url.Trim());
            var result = await _http.SendAsync(
                Request(model.Method, model.Url.Trim(), Clean(model.Body), headers!, model.TimeoutSeconds, taxCode!), ct);
            var dto = new EInvoiceTaxLookupTestDTO { Ok = result.Ok, Status = result.Status, Error = result.Error };
            if (result.Body is not null)
                FillResponse(dto, result.Body, headers!);

            // Mỗi lần gọi thử là một cuộc gọi RA NGOÀI do người dùng khởi động: ghi máy chủ đích + người gọi (không ghi địa chỉ đầy đủ, khoá hay mã số thuế).
            _logger.LogInformation("Gọi thử nguồn tra cứu mã số thuế: máy chủ {Host}, người gọi {UserId}, kết quả {Ok}", host, _currentUser.UserId, dto.Ok);
            // Kết quả lưu lại cho danh sách DO MÁY CHỦ ghi, từ lần gọi thật này, và chỉ khi gọi đúng cấu hình đã lưu (không đổi lời gọi, không đổi khoá).
            var recordable = saved is not null && sameCall && stored.SequenceEqual(headers!);
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                if (recordable)
                {
                    saved!.LastTestOk = dto.Ok;
                    saved.LastTestAt = AppClock.Now;
                }

                await LogAsync(saved?.Id ?? 0, $"Gọi thử nguồn tra cứu mã số thuế: máy chủ {host}, người gọi {_currentUser.UserId}, {(dto.Ok ? "thành công" : "không thành công")}{(recordable ? string.Empty : " (cấu hình chưa lưu, không ghi kết quả vào danh sách)")}");
                if (recordable)
                    await _sources.SaveChangesAsync(ct);
            }, cancellationToken: ct);
            dto.Recorded = recordable;
            return APIResponseWith<EInvoiceTaxLookupTestDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<EInvoiceTaxLookupTestDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<EInvoiceTaxLookupResultDTO>> LookupAsync(LookupEInvoiceTaxCodeCommand model, CancellationToken ct)
    {
        try
        {
            var taxCode = Rules.NormalizeTaxCode(model.TaxCode);
            var codeError = Rules.CheckTaxCode(taxCode);
            if (codeError is not null)
                return APIResponseWith<EInvoiceTaxLookupResultDTO>.WithMessage(false, codeError, Rules.FieldTaxCode);

            var active = (await _sources.ListWithoutHeadersAsync(ct)).Where(x => x.IsActive).ToList();
            if (active.Count == 0)
                return APIResponseWith<EInvoiceTaxLookupResultDTO>.WithMessage(false, Rules.MsgNoSource);

            // Trần TỔNG cho cả vòng các nguồn: mười nguồn × 30 giây chờ riêng sẽ giữ một yêu cầu năm phút; hết trần thì dừng, không thử nguồn kế.
            using var budget = CancellationTokenSource.CreateLinkedTokenSource(ct);
            budget.CancelAfter(LookupBudget);
            var responded = false;
            try
            {
                foreach (var item in active)
                {
                    var (source, unreadable) = await LoadAsync(item.Id, tracking: false, budget.Token);
                    if (source is null || unreadable)
                    {
                        _logger.LogWarning("Tra cứu mã số thuế: nguồn {SourceId} không đọc được khoá đã lưu", item.Id);
                        continue;
                    }

                    var headers = Rules.ParseHeaders(source.Headers);
                    var reply = await _http.SendAsync(Request(source.Method, source.Url, source.Body, headers, source.TimeoutSeconds, taxCode!), budget.Token);
                    if (!reply.Ok || reply.Body is null)
                    {
                        _logger.LogWarning("Tra cứu mã số thuế: nguồn {SourceId} trả lỗi (HTTP {Status})", source.Id, reply.Status);
                        continue;
                    }

                    var found = Read(source, reply.Body, headers, ref responded);
                    if (found is null)
                        continue;
                    found.TaxCode = taxCode!;
                    return APIResponseWith<EInvoiceTaxLookupResultDTO>.StatusOk(found);
                }
            }
            catch (OperationCanceledException) when (budget.IsCancellationRequested && !ct.IsCancellationRequested)
            {
                _logger.LogWarning("Tra cứu mã số thuế: quá trần {Seconds} giây cho cả vòng các nguồn", LookupBudget.TotalSeconds);
                return APIResponseWith<EInvoiceTaxLookupResultDTO>.WithMessage(false, Rules.MsgLookupTimeout);
            }

            return APIResponseWith<EInvoiceTaxLookupResultDTO>.WithMessage(false, responded ? Rules.MsgNotFound : Rules.MsgCallFailed);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<EInvoiceTaxLookupResultDTO>(ex); }
    }

    private static EInvoiceTaxLookupResultDTO? Read(EInvoiceTaxLookupSource source, string body, List<EInvoiceTaxLookupHeader> headers, ref bool responded)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            responded = true;
            var success = Rules.ReadPath(root, source.SuccessPath)?.Trim();
            if (!string.IsNullOrEmpty(source.SuccessValue) && !string.Equals(success, source.SuccessValue.Trim(), StringComparison.OrdinalIgnoreCase))
                return null;

            string? Value(string? path, int max)
            {
                var text = Rules.ReadPath(root, path)?.Trim();
                return string.IsNullOrEmpty(text) ? null : Rules.Cut(Rules.Redact(text, headers), max);
            }

            var name = Value(source.NamePath, NameMax);
            return name is null
                ? null
                : new EInvoiceTaxLookupResultDTO
                {
                    Name = name,
                    Address = Value(source.AddressPath, AddressMax),
                    Status = Value(source.StatusPath, StatusMax),
                    Email = Value(source.EmailPath, EmailMax),
                    SourceName = source.Name,
                };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static void FillResponse(EInvoiceTaxLookupTestDTO dto, string body, List<EInvoiceTaxLookupHeader> headers)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            dto.ResponseText = Rules.Redact(Rules.Pretty(document.RootElement), headers);
            dto.Paths = Rules.Flatten(document.RootElement);
            foreach (var path in dto.Paths)
                path.Value = Rules.Redact(path.Value, headers);
        }
        catch (JsonException)
        {
            dto.Ok = false;
            dto.Error = Rules.MsgNotJson;
            dto.ResponseText = Rules.Cut(Rules.Redact(body, headers), RawTextMax);
        }
    }

    private static EInvoiceTaxLookupHttpRequest Request(
        EInvoiceTaxLookupMethod method, string url, string? body, List<EInvoiceTaxLookupHeader> headers, int timeoutSeconds, string taxCode)
        => new(method, Rules.BuildUrl(url, taxCode), method == EInvoiceTaxLookupMethod.Post ? Rules.BuildBody(body, taxCode) : null, headers, timeoutSeconds);

    private static (string Message, string Field)? CheckConfig(EInvoiceTaxLookupMethod method, string url, string? body)
    {
        var address = (url ?? string.Empty).Trim();
        if (!Rules.IsHttpsUrl(address) || !Rules.IsSlotOutsideHost(address))
            return (Rules.MsgUrlHttps, Rules.FieldUrl);
        // Chặn ngay lúc LƯU (không đợi lúc gọi): IP viết thẳng, localhost, tên nội bộ không qua DNS công khai, cổng lạ.
        if (!Rules.IsPublicHostName(address))
            return (Rules.MsgUrlBlocked, Rules.FieldUrl);
        if (!Rules.IsAllowedPort(address))
            return (Rules.MsgUrlPort, Rules.FieldUrl);
        if (!Rules.HasCodeSlot(method, address, body))
            return (Rules.MsgNeedSlot, Rules.FieldUrl);
        return null;
    }

    private static (List<EInvoiceTaxLookupHeader>? Headers, string? Json, string? Error) BuildHeaders(
        List<EInvoiceTaxLookupHeaderInput>? inputs, IReadOnlyList<EInvoiceTaxLookupHeader> stored, string retypeFormat = Rules.MsgHeaderRetype)
    {
        var (headers, error) = Rules.MergeHeaders((inputs ?? []).Select(x => (x.Name, x.Value)).ToList(), stored, retypeFormat);
        if (error is not null)
            return (null, null, error);
        var json = Rules.SerializeHeaders(headers!);
        return Rules.FitsColumn(json, EncryptedColumnAttribute.MaxPlainBytes(EInvoiceTaxLookupSource.HeadersColumnBytes))
            ? (headers, json, null)
            : (null, null, Rules.MsgHeaderTooLong);
    }

    /// <summary>Câu báo «nhập lại khoá»: nêu rõ vì sao khoá đã lưu không được dùng lại (đổi máy chủ, hay chỉ đổi đường dẫn / cách gọi / nội dung gửi).</summary>
    private static string RetypeFormat(bool sameCall, string storedUrl, string newUrl)
        => sameCall ? Rules.MsgHeaderRetype : Rules.SameOrigin(storedUrl, newUrl.Trim()) ? Rules.MsgHeaderRetypeChanged : Rules.MsgHeaderRetypeOrigin;

    private async Task<(EInvoiceTaxLookupSource? Row, bool Unreadable)> LoadAsync(int id, bool tracking, CancellationToken ct)
    {
        try
        {
            var row = await EInvoiceSecretUnreadableException.GuardAsync(() => _sources.GetByIdAsync(id, asNoTracking: !tracking, cancellationToken: ct));
            return (row, false);
        }
        catch (EInvoiceSecretUnreadableException ex)
        {
            _logger.LogWarning(ex, "Tra cứu mã số thuế: không giải mã được khoá của nguồn {SourceId}", id);
            return (await _sources.LoadForOverwriteAsync(id, ct), true);
        }
    }

    private static void Apply(EInvoiceTaxLookupSource row, CreateEInvoiceTaxLookupSourceCommand model, string name)
    {
        row.SortOrder = model.SortOrder;
        row.Name = name;
        row.IsActive = model.IsActive;
        row.Method = model.Method;
        row.Url = model.Url.Trim();
        row.Body = Clean(model.Body);
        row.TimeoutSeconds = model.TimeoutSeconds;
        row.SuccessPath = Clean(model.SuccessPath);
        row.SuccessValue = Clean(model.SuccessValue);
        row.NamePath = model.NamePath.Trim();
        row.AddressPath = model.AddressPath.Trim();
        row.StatusPath = Clean(model.StatusPath);
        row.EmailPath = Clean(model.EmailPath);
    }

    private static List<string> ChangeLines(
        EInvoiceTaxLookupSource row, CreateEInvoiceTaxLookupSourceCommand model, string name, bool headersChanged, List<EInvoiceTaxLookupHeader> headers)
    {
        var lines = new List<string>();
        void Changed(string label, string? before, string? after)
        {
            if (!string.Equals(before ?? string.Empty, after ?? string.Empty, StringComparison.Ordinal))
                lines.Add($"{label}: {ChangeLogText.Quote(before, 200)} → {ChangeLogText.Quote(after, 200)}");
        }

        Changed("Tên nguồn", row.Name, name);
        Changed("Thứ tự", $"{row.SortOrder}", $"{model.SortOrder}");
        Changed("Trạng thái", ActiveText(row.IsActive), ActiveText(model.IsActive));
        Changed("Cách gọi", MethodText(row.Method), MethodText(model.Method));
        // Địa chỉ / nội dung gửi có thể chứa khoá trong tham số ⇒ chỉ ghi máy chủ và việc đã đổi.
        if (!string.Equals(row.Url, model.Url.Trim(), StringComparison.Ordinal))
            lines.Add($"Địa chỉ gọi: đã đổi (máy chủ {HostOf(row.Url)} → {HostOf(model.Url.Trim())})");
        if (!string.Equals(row.Body, Clean(model.Body), StringComparison.Ordinal))
            lines.Add("Nội dung gửi: đã đổi");
        Changed("Thời gian chờ (giây)", $"{row.TimeoutSeconds}", $"{model.TimeoutSeconds}");
        Changed("Trường báo thành công", row.SuccessPath, Clean(model.SuccessPath));
        Changed("Giá trị báo thành công", row.SuccessValue, Clean(model.SuccessValue));
        Changed("Trường lấy tên", row.NamePath, model.NamePath.Trim());
        Changed("Trường lấy địa chỉ", row.AddressPath, model.AddressPath.Trim());
        Changed("Trường lấy tình trạng", row.StatusPath, Clean(model.StatusPath));
        Changed("Trường lấy email", row.EmailPath, Clean(model.EmailPath));
        if (headersChanged)
            lines.Add(headers.Count == 0 ? "Khoá gửi kèm: đã xoá hết" : $"Khoá gửi kèm: đã đổi ({string.Join(", ", headers.Select(x => x.Name))}; không ghi giá trị)");
        return lines;
    }

    private Task LogAsync(long id, string line) => _logService.AddLogAsync(nameof(EInvoiceTaxLookupSource), id, line);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string ActiveText(bool active) => ChangeLogText.FlagText(active, "Đang dùng", "Ngừng dùng");

    private static string MethodText(EInvoiceTaxLookupMethod method) => method == EInvoiceTaxLookupMethod.Post ? "POST" : "GET";

    private static string HostOf(string url)
        => Uri.TryCreate(url.Replace(Rules.CodeSlot, "0", StringComparison.Ordinal), UriKind.Absolute, out var uri) ? uri.Host : "?";

    private static EInvoiceTaxLookupSourceDTO ToDto(EInvoiceTaxLookupSource row, IReadOnlyList<EInvoiceTaxLookupHeader> headers, bool unreadable) => new()
    {
        Id = row.Id,
        SortOrder = row.SortOrder,
        Name = row.Name,
        IsActive = row.IsActive,
        Method = row.Method,
        Url = row.Url,
        Body = row.Body,
        TimeoutSeconds = row.TimeoutSeconds,
        HeaderNames = headers.Select(x => new EInvoiceTaxLookupHeaderDTO { Name = x.Name }).ToList(),
        HeadersUnreadable = unreadable,
        SuccessPath = row.SuccessPath,
        SuccessValue = row.SuccessValue,
        NamePath = row.NamePath,
        AddressPath = row.AddressPath,
        StatusPath = row.StatusPath,
        EmailPath = row.EmailPath,
        LastTestOk = row.LastTestOk,
        LastTestAt = row.LastTestAt,
        ExpectedUpdatedDate = CatalogEditStamp.Of(row.UpdatedDate, row.CreatedDate),
    };

    private static SourceResponse Fail(string message, string? field = null) => APIResponseWith<EInvoiceTaxLookupSourceDTO>.WithMessage(false, message, field);
}
