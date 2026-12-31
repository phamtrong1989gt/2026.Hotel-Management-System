using System.Net;
using System.Text;
using App.Modules.PMS.Application.HotelLink;
using App.Tests.PMS.HotelScope;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Moq;

namespace App.Tests.PMS.Modules.ChannelConfig;

/// <summary>Bộ gọi Hotel Link THẬT trên máy chủ giả (không ra mạng): trả lời theo kịch bản, mã thông báo do máy chủ giả cấp.</summary>
public sealed class HotelLinkHarness : HttpMessageHandler, IHttpClientFactory
{
    public const string AuthKey = "KHOA-BI-MAT-abc123";
    public const string Password = "MAT-KHAU-API-xyz789";

    private int _tokens;

    public HotelLinkHarness(string baseUrl = "https://hotellink.test/v2/external/", bool development = false, int gapSeconds = 0)
    {
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(x => x.EnvironmentName).Returns(development ? "Development" : "Production");
        Options = new HotelLinkOptions { BaseUrl = baseUrl, UserName = "user-thu", Password = Password, CallGapSeconds = gapSeconds };
        Cache = new HotelLinkTokenCache();
        Client = new HotelLinkClient(this, Cache, new HotelLinkPacer(Clock), Clock, Microsoft.Extensions.Options.Options.Create(Options), environment.Object, Logger);
    }

    public FakeHotelLinkClock Clock { get; } = new();

    public ListLogger<HotelLinkClient> Logger { get; } = new();

    public HotelLinkOptions Options { get; }

    public HotelLinkTokenCache Cache { get; }

    public HotelLinkClient Client { get; }

    public List<SentHotelLinkRequest> Sent { get; } = [];

    /// <summary>Việc chạy MỘT lần khi máy chủ giả nhận lệnh kế tiếp (không tính xin mã) — «người khác» lưu chen vào giữa lúc đang gọi.</summary>
    public Func<Task>? DuringNextCall { get; set; }

    /// <summary>Trả lời lần lượt cho các lệnh (không tính xin mã); hết hàng thì lặp phần tử cuối.</summary>
    public Queue<(HttpStatusCode Status, string Body)> Replies { get; } = new();

    /// <summary>Trả lời cho lệnh xin mã; null = cấp mã mới mỗi lần.</summary>
    public (HttpStatusCode Status, string Body)? TokenReply { get; set; }

    public int TokenRequests => Sent.Count(x => x.Path.EndsWith("oAuth/token", StringComparison.Ordinal));

    public List<SentHotelLinkRequest> Calls => Sent.Where(x => !x.Path.EndsWith("oAuth/token", StringComparison.Ordinal)).ToList();

    public static HotelLinkCredential Credential(int hotelId = 1) => new(hotelId, "KS-001", AuthKey);

    public void Reply(string body, HttpStatusCode status = HttpStatusCode.OK) => Replies.Enqueue((status, body));

    public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = await request.Content!.ReadAsStringAsync(cancellationToken);
        var path = request.RequestUri!.ToString();
        Sent.Add(new SentHotelLinkRequest(path, request.Headers.Authorization!.ToString(), body));
        if (DuringNextCall is { } during && !path.EndsWith("oAuth/token", StringComparison.Ordinal))
        {
            DuringNextCall = null;
            await during();
        }

        (HttpStatusCode Status, string Body) reply;
        if (path.EndsWith("oAuth/token", StringComparison.Ordinal))
            reply = TokenReply ?? (HttpStatusCode.OK, $"{{\"result\":true,\"data\":{{\"Access_token\":\"TOKEN-{++_tokens}\",\"Expires_in\":\"3600\",\"Token_type\":\"Bearer\"}}}}");
        else
            reply = Replies.Count > 1 ? Replies.Dequeue() : Replies.Peek();
        if (reply.Status == 0)
            throw new HttpRequestException("đứt kết nối");
        return new HttpResponseMessage(reply.Status) { Content = new StringContent(reply.Body, Encoding.UTF8, "application/json") };
    }
}
