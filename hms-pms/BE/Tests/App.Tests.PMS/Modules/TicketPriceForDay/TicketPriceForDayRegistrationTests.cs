using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Application;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Tests.PMS.Modules.TicketPriceForDay;

/// <summary>Đăng ký THẬT của <c>AddPmsModule</c>: dịch vụ màn Giá theo ngày, dịch vụ tra giá nội bộ (VW-08) và bộ đếm tham chiếu mặc định dựng được.</summary>
public sealed class TicketPriceForDayRegistrationTests : IDisposable
{
    private readonly DayPriceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task DangKyModule_DungDuocDichVuVaTraGia_TraGiaQuaDI()
    {
        var group = _rig.SeedGroup("Khách lẻ");
        var room = _rig.SeedRoomType("DLX");
        _rig.SeedPrice(group, room, DayPriceRig.Monday, 500000m);
        var request = _rig.Request();
        var services = new ServiceCollection().AddPmsModule();
        services.AddLogging();
        services.AddSingleton<IMemoryCache>(new MemoryCache(new MemoryCacheOptions()));
        services.AddScoped<DbContext>(_ => request.Db);
        services.AddScoped<IHotelContext>(_ => request.Hotel);
        services.AddSingleton(new Mock<ICurrentUserService>().Object);
        services.AddKeyedSingleton(RepositoryRole.Operational, new Mock<ILogService>().Object);
        services.AddKeyedScoped<ITransactionExecutor>(RepositoryRole.Operational, (_, _) => new TransactionExecutor(request.Db));

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var sp = scope.ServiceProvider;

        sp.GetRequiredService<ITicketPriceForDayService>().Should().BeOfType<TicketPriceForDayService>();
        sp.GetRequiredService<IDayPriceReferenceCounter>().Should().BeOfType<NoDayPriceReferenceCounter>();
        sp.GetRequiredService<IEventPublisher>().Should().BeOfType<InProcessEventPublisher>();
        var result = await sp.GetRequiredService<IDayPriceLookup>().GetDayPriceAsync(new DayPriceQuery(1, room, group, DayPriceRig.Monday));
        (result.IsAccepted, result.Price).Should().Be((true, (decimal?)500000m));
    }
}
