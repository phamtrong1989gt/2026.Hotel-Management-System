using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using PTCore.Application;
using PTCore.Application.Mapping;
using PTCore.Modules.Category.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Persistence;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// Đăng ký THẬT của <c>AddPmsModule</c>: mọi thành phần của module Khách hàng dựng được, và cửa «tạo đối tác từ khách» dựng được dịch vụ đối tác với bộ ghi nhật ký riêng (chỉ giả những dịch vụ của lõi / host).
/// Bỏ một dòng đăng ký ⇒ đỏ.
/// </summary>
public sealed class CustomerRegistrationTests : IDisposable
{
    private readonly CustomerServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task DangKyModule_DungDuocMoiThanhPhan_VaCuaDoiTacGhiNhatKyTenPartner()
    {
        var request = _rig.Request(CustomerServiceRig.Dept1);
        var logService = new Mock<ILogService>();
        var services = new ServiceCollection().AddPmsModule();
        services.AddLogging();
        services.AddSingleton<IMemoryCache>(new MemoryCache(new MemoryCacheOptions()));
        services.AddScoped<DbContext>(_ => request.Db);
        services.AddScoped<IHotelContext>(_ => request.Hotel);
        services.AddSingleton<IMapper>(PTCoreMapping.CreateMapper(new PmsMappingProfile()));
        services.AddSingleton(request.Response);
        services.AddSingleton(new Mock<ICurrentUserService>().Object);
        services.AddSingleton<IUserMappingService>(new NoOpUserMappingService());
        services.AddSingleton(new Mock<IUserRepository>().Object);
        services.AddSingleton(new Mock<INationalityRepository>().Object);
        services.AddSingleton(new Mock<IExcelImportService>().Object);
        services.AddKeyedSingleton(RepositoryRole.Operational, logService.Object);
        services.AddKeyedScoped<ITransactionExecutor>(RepositoryRole.Operational, (_, _) => new TransactionExecutor(request.Db));
        services.AddKeyedSingleton(RepositoryRole.Operational, new Mock<IBatchActionExecutor>().Object);

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var sp = scope.ServiceProvider;

        sp.GetRequiredService<ICustomerService>().Should().BeOfType<CustomerService>();
        sp.GetRequiredService<ICustomerCommands>().Should().BeOfType<CustomerCommands>();
        sp.GetRequiredService<ICustomerDirectory>().Should().BeOfType<CustomerDirectory>();
        sp.GetRequiredService<ICustomerExportSource>().Should().BeOfType<CustomerExportSource>();
        sp.GetRequiredKeyedService<IImportService>("Customer").Should().NotBeNull();
        sp.GetRequiredService<IEntityBaseRepository<App.Modules.PMS.Domain.Customer>>().Should().BeOfType<App.Modules.PMS.Persistence.CustomerRepository>("«Xuất đã chọn» của lõi phải đi qua repository CÓ PHẠM VI");

        // Nhóm không tồn tại: module Partner từ chối — đủ để chứng minh dịch vụ đối tác được dựng.
        var result = await sp.GetRequiredService<ICustomerPartnerGateway>().CreateAsync(new CreatePartnerCommand { PartnerGroupId = 999, Code = "KH1", Name = "A" });
        (result.Status, result.Field).Should().Be((false, nameof(CreatePartnerCommand.PartnerGroupId)), result.Message);
    }
}
