using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace App.Modules.PMS.Application.HotelLink;

/// <summary>
/// Bản cài <see cref="IHotelLinkClient"/>: mọi lệnh là POST JSON, tên trường GỬI giữ đúng PascalCase của Hotel Link, đọc về không phân biệt hoa thường (R-16-01-15, 17).
/// <para>[Rule] 401 ⇒ xin mã mới MỘT lần; 429 chờ 15 giây, lỗi tạm khác chờ 3 giây, thử lại tối đa hai lần (R-16-01-16, 18).</para>
/// <para>[Rule] Chữ nào ra khỏi lớp này (câu lỗi, thân gửi / nhận) đều đã qua <see cref="HotelLinkRedactor"/>.</para>
/// </summary>
public sealed class HotelLinkClient : IHotelLinkClient
{
    public const string HttpClientName = "pms-hotel-link";

    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private const int MaxRetries = 2;
    private static readonly TimeSpan RateLimitWait = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan TransientWait = TimeSpan.FromSeconds(3);

    private static readonly JsonSerializerOptions Read = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new HotelLinkStringConverter(), new HotelLinkNumberConverter(), new HotelLinkDateConverter() },
    };

    private readonly IHttpClientFactory _http;
    private readonly HotelLinkTokenCache _tokens;
    private readonly HotelLinkPacer _pacer;
    private readonly IHotelLinkClock _clock;
    private readonly HotelLinkOptions _options;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<HotelLinkClient> _logger;

    public HotelLinkClient(IHttpClientFactory http, HotelLinkTokenCache tokens, HotelLinkPacer pacer, IHotelLinkClock clock,
        IOptions<HotelLinkOptions> options, IHostEnvironment environment, ILogger<HotelLinkClient> logger)
    {
        _http = http;
        _tokens = tokens;
        _pacer = pacer;
        _clock = clock;
        _options = options.Value;
        _environment = environment;
        _logger = logger;
    }

    public Task<HotelLinkResult<HotelLinkRoomList>> GetRoomTypesAsync(HotelLinkCredential credential, CancellationToken ct = default)
        => CallAsync(credential, "pms/getRatePlans", [], data => Parse<HotelLinkRoomList>(data) is { Rooms: not null } list ? list : null, ct);

    public Task<HotelLinkResult<HotelLinkBookingList>> GetBookingsAsync(HotelLinkCredential credential, DateOnly startDate, DateOnly endDate, HotelLinkDateFilter filter, CancellationToken ct = default)
        => CallAsync(credential, "pms/getBookings",
            new() { ["StartDate"] = Day(startDate), ["EndDate"] = Day(endDate), ["DateFilter"] = filter.ToString() },
            data => Parse<HotelLinkBookingList>(data) is { Bookings: not null } list ? list : null, ct);

    public Task<HotelLinkResult<HotelLinkNothing>> ReadNotificationAsync(HotelLinkCredential credential, IReadOnlyList<string> bookingIds, CancellationToken ct = default)
        => CallAsync(credential, "pms/readNotification", new() { ["Bookings"] = bookingIds }, _ => new HotelLinkNothing(), ct);

    public Task<HotelLinkResult<HotelLinkInventoryList>> GetInventoryAsync(HotelLinkCredential credential, IReadOnlyList<string> roomIds, DateOnly from, DateOnly to, CancellationToken ct = default)
        => CallAsync(credential, "pms/getInventory",
            new() { ["Rooms"] = roomIds, ["DateRange"] = Range(from, to) },
            data => Parse<HotelLinkInventoryList>(data) is { Inventories: not null } list ? list : null, ct);

    public Task<HotelLinkResult<HotelLinkNothing>> SaveInventoryAsync(HotelLinkCredential credential, IReadOnlyList<HotelLinkInventoryLine> lines, CancellationToken ct = default)
    {
        var inventories = lines.GroupBy(x => x.RoomId, StringComparer.Ordinal).Select(room => new Dictionary<string, object>
        {
            ["RoomId"] = room.Key,
            ["Availabilities"] = room.Select(x => new Dictionary<string, object>
            {
                ["DateRange"] = Range(x.From, x.To), ["Quantity"] = x.Quantity, ["ReleasePeriod"] = "0", ["Action"] = "Set",
            }).ToList(),
        }).ToList();
        return CallAsync(credential, "pms/saveInventory", new() { ["Inventories"] = inventories }, _ => new HotelLinkNothing(), ct);
    }

    private static string Day(DateOnly date) => date.ToString(HotelLinkDateConverter.Format, CultureInfo.InvariantCulture);

    private static Dictionary<string, object> Range(DateOnly from, DateOnly to) => new() { ["From"] = Day(from), ["To"] = Day(to) };

    private static T? Parse<T>(JsonElement data) where T : class
        => data.ValueKind == JsonValueKind.Object ? data.Deserialize<T>(Read) : null;

    private async Task<HotelLinkResult<T>> CallAsync<T>(HotelLinkCredential credential, string path, Dictionary<string, object> fields,
        Func<JsonElement, T?> parse, CancellationToken ct) where T : class
    {
        fields["Credential"] = new Dictionary<string, object> { ["HotelId"] = credential.PropertyCode, ["HotelAuthenticationChannelKey"] = credential.AuthKey };
        fields["Lang"] = "vi";
        var body = JsonSerializer.Serialize(fields);
        var request = HotelLinkRedactor.Redact(body, credential.AuthKey);
        var secrets = new[] { credential.AuthKey, _options.Password };

        if (!TryResolve(path, out var uri))
            return Fail<T>(HotelLinkErrorKind.VinhVien, "Địa chỉ Hotel Link phải là HTTPS", request);

        var retries = 0;
        var renewed = false;
        while (true)
        {
            var token = await _tokens.GetAsync(_clock.Now, FetchTokenAsync, ct);
            if (!token.Ok)
            {
                if (token.Error == HotelLinkErrorKind.TamThoi && retries < MaxRetries)
                {
                    retries++;
                    await _clock.DelayAsync(TransientWait, ct);
                    continue;
                }

                return Fail<T>(token.Error!.Value, token.Message, request, token.ResponsePayload, token.AccountRejected);
            }

            HttpStatusCode status;
            string text;
            using (await _pacer.EnterAsync(credential.HotelId, TimeSpan.FromSeconds(Math.Max(0, _options.CallGapSeconds)), ct))
            {
                try
                {
                    (status, text) = await SendAsync(uri, new AuthenticationHeaderValue(token.Data!.Type, token.Data.Value), body, ct);
                }
                catch (Exception ex) when (IsTransport(ex, ct))
                {
                    (status, text) = (0, string.Empty);
                    _logger.LogWarning("Hotel Link không trả lời lệnh {Path} ({Failure})", path, ex.GetType().Name);
                }
            }

            if (status == HttpStatusCode.Unauthorized && !renewed)
            {
                renewed = true;
                _tokens.Invalidate(token.Data!);
                continue;
            }

            var response = HotelLinkRedactor.Redact(text, [.. secrets, token.Data!.Value]);
            if (status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                return Fail<T>(HotelLinkErrorKind.XacThuc, "Hotel Link từ chối xác thực", request, response);

            if (status == 0 || status == HttpStatusCode.TooManyRequests || (int)status >= 500)
            {
                if (retries < MaxRetries)
                {
                    retries++;
                    await _clock.DelayAsync(status == HttpStatusCode.TooManyRequests ? RateLimitWait : TransientWait, ct);
                    continue;
                }

                return Fail<T>(HotelLinkErrorKind.TamThoi, "Hotel Link chưa trả lời", request, response);
            }

            return Interpret(status, text, parse, request, response, [.. secrets, token.Data.Value]);
        }
    }

    private static HotelLinkResult<T> Interpret<T>(HttpStatusCode status, string text, Func<JsonElement, T?> parse, string? request, string? response, string?[] secrets) where T : class
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || Property(root, "result") is not { ValueKind: JsonValueKind.True or JsonValueKind.False } result)
                return Fail<T>(HotelLinkErrorKind.KhongRo, "Trả lời không đúng dạng", request, response);

            if (result.ValueKind == JsonValueKind.False)
            {
                var message = Property(root, "message") is { ValueKind: JsonValueKind.String } m ? m.GetString() : null;
                var refused = string.IsNullOrWhiteSpace(message)
                    ? Fail<T>(HotelLinkErrorKind.KhongRo, "Hotel Link từ chối, không nêu lý do", request, response)
                    : Fail<T>(HotelLinkErrorKind.VinhVien, HotelLinkRedactor.Redact(message, secrets), request, response);
                return refused with { Refused = true };
            }

            // Mã HTTP lỗi mà thân lại báo thành công (hoặc bị chuyển hướng) ⇒ không tin.
            if ((int)status is < 200 or >= 300)
                return Fail<T>(HotelLinkErrorKind.KhongRo, $"Hotel Link trả mã lỗi {status:D}", request, response);

            var data = parse(Property(root, "data") ?? default);
            return data is null
                ? Fail<T>(HotelLinkErrorKind.KhongRo, "Dữ liệu trả về không đọc được", request, response)
                : new HotelLinkResult<T> { Data = data, RequestPayload = request, ResponsePayload = response };
        }
        catch (JsonException)
        {
            return Fail<T>(HotelLinkErrorKind.KhongRo, "Dữ liệu trả về không đọc được", request, response);
        }
    }

    private async Task<HotelLinkResult<HotelLinkToken>> FetchTokenAsync(CancellationToken ct)
    {
        if (!TryResolve("oAuth/token", out var uri))
            return Fail<HotelLinkToken>(HotelLinkErrorKind.VinhVien, "Địa chỉ Hotel Link phải là HTTPS", null);

        var basic = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_options.UserName}:{_options.Password}"));
        HttpStatusCode status;
        string text;
        try
        {
            (status, text) = await SendAsync(uri, new AuthenticationHeaderValue("Basic", basic), "{}", ct);
        }
        catch (Exception ex) when (IsTransport(ex, ct))
        {
            _logger.LogWarning("Hotel Link không trả lời lệnh xin mã thông báo ({Failure})", ex.GetType().Name);
            return Fail<HotelLinkToken>(HotelLinkErrorKind.TamThoi, "Hotel Link chưa trả lời", null);
        }

        if (status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            return Fail<HotelLinkToken>(HotelLinkErrorKind.XacThuc, "Hotel Link từ chối tài khoản API", null, accountRejected: true);
        if (status == HttpStatusCode.TooManyRequests || (int)status >= 500)
            return Fail<HotelLinkToken>(HotelLinkErrorKind.TamThoi, "Hotel Link chưa trả lời", null);

        try
        {
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Object && Property(root, "result") is { ValueKind: JsonValueKind.False })
                return Fail<HotelLinkToken>(HotelLinkErrorKind.XacThuc, "Hotel Link từ chối tài khoản API", null, accountRejected: true);

            if (root.ValueKind == JsonValueKind.Object && Property(root, "data") is { ValueKind: JsonValueKind.Object } data
                && Property(data, "Access_token") is { ValueKind: JsonValueKind.String } value && value.GetString() is { Length: > 0 } token)
            {
                var type = Property(data, "Token_type") is { ValueKind: JsonValueKind.String } t && t.GetString() is { Length: > 0 } name ? name : "Bearer";
                var seconds = Property(data, "Expires_in") is { } e && int.TryParse(e.ValueKind == JsonValueKind.String ? e.GetString() : e.GetRawText(), out var parsed) ? parsed : 0;
                return new HotelLinkResult<HotelLinkToken> { Data = new HotelLinkToken(type, token, _clock.Now.AddSeconds(seconds - 60)) };
            }
        }
        catch (JsonException)
        {
            // Rơi xuống «không đọc được»; thân không giữ vì có thể chứa mã thông báo.
        }

        return Fail<HotelLinkToken>(HotelLinkErrorKind.KhongRo, "Không đọc được mã thông báo của Hotel Link", null);
    }

    private async Task<(HttpStatusCode Status, string Body)> SendAsync(Uri uri, AuthenticationHeaderValue authorization, string body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, uri) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        request.Headers.Authorization = authorization;
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        var client = _http.CreateClient(HttpClientName);
        using var response = await client.SendAsync(request, ct);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(ct));
    }

    private bool TryResolve(string path, out Uri uri)
    {
        uri = null!;
        var root = _options.BaseUrl?.Trim() ?? string.Empty;
        if (!root.EndsWith('/'))
            root += "/";
        if (!Uri.TryCreate(root, UriKind.Absolute, out var parsed))
            return false;
        if (parsed.Scheme != Uri.UriSchemeHttps && !(parsed.Scheme == Uri.UriSchemeHttp && _environment.IsDevelopment() && parsed.IsLoopback))
            return false;
        uri = new Uri(parsed, path);
        return true;
    }

    // Huỷ của người gọi đi tiếp; hết giờ của HttpClient cũng là TaskCanceledException nhưng là lỗi tạm.
    private static bool IsTransport(Exception ex, CancellationToken ct)
        => !ct.IsCancellationRequested && ex is HttpRequestException or TaskCanceledException or IOException;

    private static JsonElement? Property(JsonElement element, string name)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                return property.Value;
        }

        return null;
    }

    private static HotelLinkResult<T> Fail<T>(HotelLinkErrorKind kind, string? message, string? request, string? response = null, bool accountRejected = false)
        => new() { Error = kind, Message = message, RequestPayload = request, ResponsePayload = response, AccountRejected = accountRejected };
}
