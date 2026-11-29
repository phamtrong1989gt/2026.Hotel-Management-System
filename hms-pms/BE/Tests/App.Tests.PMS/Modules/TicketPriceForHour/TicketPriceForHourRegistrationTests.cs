using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Application;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;
using Rig = App.Tests.PMS.Modules.TicketPriceForHour.TicketPriceForHourRig;

namespace App.Tests.PMS.Modules.TicketPriceForHour;

/// <summary>Đăng ký DI của module: dịch vụ dựng được qua <c>AddPmsModule</c> và tra giá giờ chạy qua DI.</summary>
public sealed class TicketPriceForHourRegistrationTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Tra giá giờ nội bộ và bộ đếm DC-12 mặc định lấy từ DI.</summary>
    [Fact]
    public async Task DangKyModule_TraGiaGioQuaDI_BoDemMacDinh()
    {
        await _rig.CreateActiveAsync("A", Rig.Deluxe, Rig.Walkin, 1);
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

        sp.GetRequiredService<ITicketPriceForHourReferenceCounter>().Should().BeOfType<NoTicketPriceForHourReferenceCounter>();
        var result = await sp.GetRequiredService<IHourPriceLookup>().LookupAsync(new HourPriceRequest(1, Rig.Deluxe, Rig.Walkin, Rig.MinutesBlock + 1, Rig.Monday));
        (result.Success, result.Price, result.AppliedHour).Should().Be((true, (decimal?)1001m, (int?)1));
        services.Count(x => x.ServiceType == typeof(ITicketPriceForHourService) || x.ServiceType == typeof(ITicketPriceForHourItemService) || x.ServiceType == typeof(ITicketPriceHourSettingService))
            .Should().Be(3, "ba dịch vụ của module đăng ký đúng một lần");
    }
}
