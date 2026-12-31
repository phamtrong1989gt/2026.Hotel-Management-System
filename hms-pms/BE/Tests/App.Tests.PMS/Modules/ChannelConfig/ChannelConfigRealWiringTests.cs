using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelLink;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.EInvoiceProvider;
using App.Tests.PMS.Modules.Hotel;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.AuditLog.Application;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.ChannelConfig;

/// <summary>Đăng ký DI THẬT của module, và công tắc đi qua <see cref="HotelService"/> thật lồng trong giao dịch của màn.</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class ChannelConfigRealWiringTests
{
    private static ServiceProvider Module(params (string Key, string Value)[] settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings.ToDictionary(x => x.Key, x => (string?)x.Value)).Build();
        return new ServiceCollection().AddSingleton<IConfiguration>(configuration).AddPmsModule().BuildServiceProvider();
    }

    [Fact]
    public void BoGoi_KhongTheoChuyenHuong_HetGio30Giay()
    {
        using var provider = Module();

        var handler = provider.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(HotelLinkClient.HttpClientName);
        while (handler is DelegatingHandler { InnerHandler: { } inner })
            handler = inner;

        handler.Should().BeOfType<SocketsHttpHandler>().Which.AllowAutoRedirect.Should().BeFalse();
        provider.GetRequiredService<IHttpClientFactory>().CreateClient(HotelLinkClient.HttpClientName).Timeout.Should().Be(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void CauHinhMayChu_DocDungKhoa()
    {
        using var provider = Module(("Pms:HotelLink:PublicBaseUrl", "https://pms.example.test"), ("Pms:HotelLink:CallGapSeconds", "7"));

        var options = provider.GetRequiredService<IOptions<HotelLinkOptions>>().Value;

        (options.PublicBaseUrl, options.CallGapSeconds).Should().Be(("https://pms.example.test", 7));
        options.BaseUrl.Should().StartWith("https://");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task BatCongTac_QuaHotelServiceThat_CungMotGiaoDich(bool stateWriteFails)
    {
        using var hotels = new HotelServiceRig(roleHotelId: 1);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var id = await hotels.CreateAsync();
        id.Should().Be(1);
        if (stateWriteFails)
            hotels.Execute("DROP TABLE \"ChannelConnectionState\"");
        var service = Service(hotels, cache);

        var result = await service.SetActive(new SetChannelActiveCommand { Active = true });

        result.Status.Should().Be(!stateWriteFails, result.Message);
        hotels.Count("SELECT COUNT(*) FROM \"Hotel\" WHERE ChannelSyncEnabled = 1").Should().Be(stateWriteFails ? 0 : 1);
        hotels.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Kết nối kênh bán:%'").Should().Be(stateWriteFails ? 0 : 1);
        hotels.Count("SELECT COUNT(*) FROM \"ChannelConnection\"").Should().Be(stateWriteFails ? 0 : 1);
    }

    private static ChannelConfigService Service(HotelServiceRig rig, IMemoryCache cache)
    {
        var db = rig.Db;
        var hotel = db.Ambient!;
        var user = new FakeCurrentUserService(HotelServiceRig.RoleDepartment) { UserId = 7 };
        var states = new ChannelConnectionStateRepository(db, cache, hotel);
        return new ChannelConfigService(
            NullLogger<ChannelConfigService>.Instance, new ChannelConnectionRepository(db, cache, hotel), states, new ChannelRoomMapRepository(db, cache, hotel),
            new ChannelChangeRepository(db, cache, hotel), new RoomTypeRepository(db, cache, hotel), new RoomRepository(db, cache, hotel), new ZoneRepository(db, cache, hotel),
            new BookingStatusRepository(db, cache, hotel), new PartnerRepository(db, cache, hotel), new PaymentRepository(db, cache, hotel), new HotelRepository(db, cache),
            hotel, Mock.Of<ITimeSystemView>(), rig.Service, new ChannelConnectionStateStore(states),
            Mock.Of<IChannelSyncLogWriter>(), Mock.Of<IChannelOrderRequeue>(), Mock.Of<IHotelLinkClient>(), new ChannelActionThrottle(new FakeHotelLinkClock()),
            Options.Create(new HotelLinkOptions()), Options.Create(new ChannelConnectionOptions { Available = true }),
            user, new FakeAuthorizedUserResolver(), new LogService(new LogRepository(db, cache), user), new TransactionExecutor(db));
    }
}
