using System.Net;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Gọi nguồn tra cứu với đủ các lớp chắn SSRF (quyết định EInvoice #41): chỉ https, tên miền công khai (không IP viết thẳng / tên nội bộ), chỉ cổng 443 và 8443;
/// địa chỉ IP phân giải được kiểm bằng <see cref="EInvoiceTaxLookupAddressRules"/> (lõi <c>SsrfGuard.IsPublicAddress</c> + dạng IPv6 bọc IPv4) ở HAI lượt — lượt đầu báo lỗi sớm, lượt hai
/// ngay lúc nối và NỐI ĐÚNG địa chỉ vừa kiểm (ghim IP, chống DNS rebinding); KHÔNG tự chuyển hướng, không cookie, không proxy; giới hạn thời gian và kích thước phản hồi.
/// Không ghi log địa chỉ, header hay nội dung.
/// </summary>
public sealed class EInvoiceTaxLookupHttp : IEInvoiceTaxLookupHttp, IDisposable
{
    /// <summary>Số byte phản hồi tối đa (256 KB).</summary>
    public const int MaxResponseBytes = 256 * 1024;

    private readonly HttpClient _http;
    private readonly Func<string, CancellationToken, Task<IPAddress[]>> _resolver;
    private readonly Func<IPAddress, int, CancellationToken, ValueTask<Stream>> _connector;

    /// <summary>
    /// Dựng với bộ xử lý thật. <paramref name="handler"/>, <paramref name="resolver"/> (phân giải tên miền) và <paramref name="connector"/> (mở kết nối tới đúng một địa chỉ IP)
    /// chỉ để kiểm thử; không truyền ⇒ dùng DNS và TCP thật.
    /// </summary>
    public EInvoiceTaxLookupHttp(
        HttpMessageHandler? handler = null,
        Func<string, CancellationToken, Task<IPAddress[]>>? resolver = null,
        Func<IPAddress, int, CancellationToken, ValueTask<Stream>>? connector = null)
    {
        _resolver = resolver ?? ((host, ct) => Dns.GetHostAddressesAsync(host, ct));
        _connector = connector ?? TcpConnectAsync;
        _http = new HttpClient(handler ?? BuildHandler(), disposeHandler: true) { Timeout = Timeout.InfiniteTimeSpan };
    }

    /// <inheritdoc />
    public async Task<EInvoiceTaxLookupHttpResult> SendAsync(EInvoiceTaxLookupHttpRequest request, CancellationToken ct)
    {
        if (!Uri.TryCreate(request.Url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo)
            || !EInvoiceTaxLookupRules.IsAllowedPort(request.Url) || !EInvoiceTaxLookupRules.IsPublicHostName(request.Url))
            return new EInvoiceTaxLookupHttpResult(0, null, EInvoiceTaxLookupRules.MsgBlocked);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(request.TimeoutSeconds, 1, 30)));
        try
        {
            // Lượt 1: báo lỗi sớm, rõ nghĩa. Lượt 2 (lúc nối thật) mới là lớp bảo vệ — xem ConnectCheckedAsync.
            if (await ResolveAllowedAsync(uri.IdnHost, timeout.Token) is null)
                return new EInvoiceTaxLookupHttpResult(0, null, EInvoiceTaxLookupRules.MsgBlocked);

            using var message = BuildMessage(request, uri);
            using var response = await _http.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            var status = (int)response.StatusCode;
            if (!response.IsSuccessStatusCode)
                return new EInvoiceTaxLookupHttpResult(status, null, string.Format(EInvoiceTaxLookupRules.MsgHttpStatus, status));
            if (response.Content.Headers.ContentLength > MaxResponseBytes)
                return new EInvoiceTaxLookupHttpResult(status, null, EInvoiceTaxLookupRules.MsgTooLarge);

            await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
            var buffer = new byte[MaxResponseBytes + 1];
            var length = await stream.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, timeout.Token);
            return length > MaxResponseBytes
                ? new EInvoiceTaxLookupHttpResult(status, null, EInvoiceTaxLookupRules.MsgTooLarge)
                : new EInvoiceTaxLookupHttpResult(status, Encoding.UTF8.GetString(buffer, 0, length).TrimStart('﻿'), null);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return new EInvoiceTaxLookupHttpResult(0, null, EInvoiceTaxLookupRules.MsgTimeout);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or SocketException or FormatException or InvalidOperationException or AuthenticationException)
        {
            return new EInvoiceTaxLookupHttpResult(0, null, EInvoiceTaxLookupRules.MsgConnect);
        }
    }

    /// <summary>
    /// Hàm làm gì: phân giải tên miền (hoặc đọc địa chỉ IP viết thẳng) rồi kiểm TỪNG địa chỉ bằng <see cref="EInvoiceTaxLookupAddressRules.IsAllowedTarget"/>. Mỗi lần gọi phân giải lại, không nhớ lượt trước.
    /// Tham số: <paramref name="host"/> tên máy chủ; <paramref name="ct"/> huỷ. Trả về: các địa chỉ đã được phép (để nối), hoặc null khi không có địa chỉ nào hoặc CÓ MỘT địa chỉ bị chặn. Tác dụng phụ: một lượt DNS.
    /// </summary>
    public async Task<IPAddress[]?> ResolveAllowedAsync(string host, CancellationToken ct)
    {
        var name = host.Trim('[', ']').TrimEnd('.');
        var resolved = IPAddress.TryParse(name, out var literal) ? [literal] : await _resolver(name, ct);
        return resolved.Length == 0 || !resolved.All(EInvoiceTaxLookupAddressRules.IsAllowedTarget) ? null : resolved;
    }

    /// <summary>
    /// Hàm làm gì: lớp GHIM IP chạy lúc nối thật của <see cref="SocketsHttpHandler"/> — kiểm cổng, phân giải LẠI, kiểm lại mọi địa chỉ rồi nối thẳng tới đúng địa chỉ IP đã kiểm (không để thư viện tự phân giải lần nữa).
    /// Tham số: <paramref name="host"/>, <paramref name="port"/>, <paramref name="ct"/>. Trả về: luồng đã nối. Tác dụng phụ: một lượt DNS + một kết nối TCP. Lỗi: <see cref="HttpRequestException"/> khi bị chặn hoặc không nối được.
    /// </summary>
    public async ValueTask<Stream> ConnectCheckedAsync(string host, int port, CancellationToken ct)
    {
        if (!EInvoiceTaxLookupRules.AllowedPorts.Contains(port))
            throw new HttpRequestException("Cổng không được phép.");
        var resolved = await ResolveAllowedAsync(host, ct) ?? throw new HttpRequestException("Địa chỉ đích không được phép.");

        Exception? last = null;
        foreach (var address in resolved)
        {
            try
            {
                return await _connector(address, port, ct);
            }
            catch (Exception ex) when (ex is SocketException or IOException)
            {
                last = ex;
            }
        }

        throw new HttpRequestException("Không nối được tới nguồn.", last);
    }

    /// <inheritdoc />
    public void Dispose() => _http.Dispose();

    private static HttpRequestMessage BuildMessage(EInvoiceTaxLookupHttpRequest request, Uri uri)
    {
        var message = new HttpRequestMessage(request.Method == EInvoiceTaxLookupMethod.Post ? HttpMethod.Post : HttpMethod.Get, uri);
        if (request.Method == EInvoiceTaxLookupMethod.Post)
            message.Content = new StringContent(request.Body ?? string.Empty, Encoding.UTF8, "application/json");
        message.Headers.TryAddWithoutValidation("User-Agent", "PMS-TaxLookup/1.0");

        var hasAccept = false;
        foreach (var header in request.Headers)
        {
            hasAccept |= string.Equals(header.Name, "Accept", StringComparison.OrdinalIgnoreCase);
            if (message.Content is not null && header.Name.StartsWith("Content-", StringComparison.OrdinalIgnoreCase))
            {
                message.Content.Headers.Remove(header.Name);
                message.Content.Headers.TryAddWithoutValidation(header.Name, header.Value);
            }
            else
            {
                message.Headers.TryAddWithoutValidation(header.Name, header.Value);
            }
        }

        if (!hasAccept)
            message.Headers.TryAddWithoutValidation("Accept", "application/json");
        return message;
    }

    private SocketsHttpHandler BuildHandler() => new()
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        UseProxy = false,
        AutomaticDecompression = DecompressionMethods.None,
        MaxResponseHeadersLength = 16,
        ConnectTimeout = TimeSpan.FromSeconds(10),
        PooledConnectionLifetime = TimeSpan.FromMinutes(1),
        ConnectCallback = async (context, ct) => await ConnectCheckedAsync(context.DnsEndPoint.Host, context.DnsEndPoint.Port, ct),
    };

    private static async ValueTask<Stream> TcpConnectAsync(IPAddress address, int port, CancellationToken ct)
    {
        var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(new IPEndPoint(address, port), ct);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
