using App.Modules.PMS.Application;
using App.Modules.PMS.Controllers;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.EInvoiceProvider;
using App.Tests.PMS.Modules.Reservation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PTCore.AspNetCore;
using System.Reflection;

namespace App.Tests.PMS.Modules.ChannelOrder;

/// <summary>Cửa webhook ẩn danh và job kéo đơn: chỉ «xin kéo ngay», không dò được mã, không ghi mã vào log; lịch kéo đúng hạn.</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class ChannelWebhookTests : IDisposable
{
    private readonly ChannelOrderRig _rig = new();
    private readonly ChannelOrderJobHost _host;
    private readonly ListLogger<ChannelWebhookService> _log = new();

    public ChannelWebhookTests() => _host = new ChannelOrderJobHost(_rig);

    public void Dispose()
    {
        _host.Dispose();
        _rig.Dispose();
    }

    private ChannelWebhookService Webhook() => new(_log, new ChannelWebhookLookup(_host), _host.Scope);

    private long Requested() => _rig.Count("SELECT COUNT(*) FROM \"ChannelConnectionState\" WHERE PullRequestedAt IS NOT NULL");

    [Fact]
    public async Task MaDung_DatXinKeo_KhongGoiHotelLink()
    {
        await Webhook().SignalAsync(ChannelOrderRig.Key);

        Requested().Should().Be(1);
        _rig.Link.Fetches.Should().Be(0);
        _rig.Orders().Should().Be(0);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("sai")]
    [InlineData("khoa-webhook_ABC123")]
    [InlineData("' OR 1=1 --")]
    public async Task MaSai_KhongLamGi(string? key)
    {
        await Webhook().SignalAsync(key);

        Requested().Should().Be(0);
        _log.Entries.Should().BeEmpty();
    }

    [Theory]
    [InlineData("UPDATE \"Hotel\" SET ChannelSyncEnabled = 0")]
    [InlineData("UPDATE \"Hotel\" SET Status = 0")]
    public async Task KhachSanTatHoacNgung_KhongDatGi(string change)
    {
        _rig.Rig.Base.Execute(change);

        await Webhook().SignalAsync(ChannelOrderRig.Key);

        Requested().Should().Be(0);
    }

    [Fact]
    public async Task ThanhPhanLoi_KhongNem_KhongGhiMa()
    {
        _rig.Rig.Base.Execute("DROP TABLE \"ChannelConnectionState\"");

        await Webhook().SignalAsync(ChannelOrderRig.Key);

        _log.Entries.Should().NotBeEmpty();
        _log.Entries.Should().OnlyContain(x => !x.Message.Contains(ChannelOrderRig.Key) && x.Exception == null);
    }

    [Fact]
    public async Task Controller_Luon200Rong_CheMaTrongDuongDan_VaKhaiAnDanh()
    {
        var service = new Moq.Mock<IChannelWebhookService>();
        var http = new DefaultHttpContext();
        http.Request.Path = "/api/main/ChannelWebhook/" + ChannelOrderRig.Key;
        var controller = new ChannelWebhookController(service.Object) { ControllerContext = new ControllerContext { HttpContext = http } };

        ChannelWebhookPathStartupFilter.Mask(http);
        var result = await controller.Signal(default);
        service.Verify(x => x.SignalAsync(ChannelOrderRig.Key, default), Moq.Times.Once);

        result.Should().BeOfType<OkResult>();
        http.Request.Path.Value.Should().Be("/api/main/ChannelWebhook");
        var type = typeof(ChannelWebhookController);
        type.GetCustomAttribute<AllowAnonymousAttribute>().Should().NotBeNull();
        type.GetCustomAttribute<EnableRateLimitingAttribute>()!.PolicyName.Should().Be("webhook");
        type.GetCustomAttribute<DisableApiEncryptionAttribute>().Should().NotBeNull();
        type.GetMethod(nameof(ChannelWebhookController.Signal))!.GetCustomAttribute<RequestSizeLimitAttribute>().Should().NotBeNull();
    }

    private ChannelPullScheduler Scheduler() => new(_host.Provider.GetRequiredService<IServiceScopeFactory>(), _host.Provider, _host.Scope,
        Options.Create(new ChannelPullOptions()), NullLogger<ChannelPullScheduler>.Instance);

    [Fact]
    public async Task Job_KeoKhiToiHan_WebhookThiKeoNgay_TatKeoThiChiAp()
    {
        _rig.Link.Bookings = [ChannelOrderRig.Booking()];
        var scheduler = Scheduler();

        (await scheduler.TickOnceAsync(DateTime.Now, default)).Should().Be(1);
        _rig.Order().ReceivedVia.Should().Be(EChannelReceivedVia.Schedule);
        _rig.Rig.Base.Execute("UPDATE \"ChannelConnection\" SET PullIntervalMinutes = 30");

        await scheduler.TickOnceAsync(DateTime.Now.AddMinutes(5), default);
        _rig.Link.Fetches.Should().Be(1, "chưa tới hạn");

        await Webhook().SignalAsync(ChannelOrderRig.Key);
        _rig.Link.Bookings = [ChannelOrderRig.Booking("HL-2", arrivalOffset: 10)];
        await scheduler.TickOnceAsync(DateTime.Now.AddMinutes(5), default);
        _rig.Order("HL-2").ReceivedVia.Should().Be(EChannelReceivedVia.Webhook);
        Requested().Should().Be(0);

        await scheduler.TickOnceAsync(DateTime.Now.AddMinutes(31), default);
        _rig.Link.Fetches.Should().Be(3);

        _rig.Rig.Base.Execute("UPDATE \"ChannelConnection\" SET PullEnabled = 0");
        _rig.Rig.Base.Execute($"UPDATE \"ChannelOrder\" SET Status = {(int)EChannelOrderStatus.Pending}, NextAttemptAt = NULL WHERE ChannelOrderCode = 'HL-2'");
        await scheduler.TickOnceAsync(DateTime.Now.AddHours(2), default);
        _rig.Link.Fetches.Should().Be(3, "tắt «Kéo đơn»");
        _rig.Order("HL-2").Status.Should().Be(EChannelOrderStatus.Applied);
    }

    [Fact]
    public async Task Job_ChuaCauHinhTaiKhoan_KhongChay()
    {
        using var host = new ChannelOrderJobHost(_rig, runAsUserId: 0);
        var scheduler = new ChannelPullScheduler(host.Provider.GetRequiredService<IServiceScopeFactory>(), host.Provider, host.Scope,
            Options.Create(new ChannelPullOptions()), NullLogger<ChannelPullScheduler>.Instance);

        await scheduler.TickOnceAsync(DateTime.Now, default);

        _rig.Link.Fetches.Should().Be(0);
    }
}
