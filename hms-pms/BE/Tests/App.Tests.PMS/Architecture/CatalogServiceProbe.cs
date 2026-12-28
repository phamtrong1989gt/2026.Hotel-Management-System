using App.Api.PMS.Persistence;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using MapsterMapper;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PTCore.Application.Mapping;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Platform.Application;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Architecture;

/// <summary>Giàn thử dùng chung cho các test soi NHIỀU danh mục: CSDL SQLite trống + trọn bộ đăng ký DI thật của PMS, khách sạn của request = 1.</summary>
internal static class CatalogServiceProbe
{
    /// <summary>Hàm làm gì: gieo dữ liệu rồi gọi MỘT hàm bất đồng bộ của một dịch vụ. Trả về: kết quả của hàm (phong bì). Tác dụng phụ: chỉ trong CSDL tạm.</summary>
    /// <param name="service">Interface dịch vụ.</param>
    /// <param name="method">Tên hàm.</param>
    /// <param name="signature">Kiểu các tham số.</param>
    /// <param name="args">Giá trị các tham số.</param>
    /// <param name="seed">Gieo dữ liệu trước khi gọi.</param>
    public static async Task<object> CallAsync(Type service, string method, Type[] signature, object[] args, Action<CatalogRowSeeder> seed)
    {
        HttpContextStub.EnsureInit();
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        await using var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        seed(new CatalogRowSeeder(db, connection));

        var services = PmsModuleFullWiringTests.Compose(connection);
        services.AddSingleton<PTCore.Application.ICurrentUserService>(new FakeCurrentUserService(11) { UserId = 7 });
        services.AddScoped<PTCore.AspNetCore.IAuthorizedUserResolver>(_ => new FakeAuthorizedUserResolver());
        services.Replace(ServiceDescriptor.Scoped<IHotelResolver>(_ => new FakeHotelResolver(new Dictionary<int, int> { [11] = 1 })));
        services.AddScoped<PTCore.Application.IResponseService>(sp => new ResponseService(sp.GetRequiredService<IMapper>(), new NoOpUserMappingService()));
        services.AddKeyedScoped<PTCore.Persistence.Base.ITransactionExecutor>(RepositoryRole.Operational, (sp, _) => new TransactionExecutor(sp.GetRequiredService<OperationalContext>()));
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var hotel = scope.ServiceProvider.GetRequiredService<IHotelContext>();
        await hotel.PrefetchAsync();
        ((ProbeOperationalContext)scope.ServiceProvider.GetRequiredService<OperationalContext>()).Ambient = hotel;

        var instance = scope.ServiceProvider.GetRequiredService(service);
        var task = (Task)instance.GetType().GetMethod(method, signature)!.Invoke(instance, args)!;
        await task;
        return task.GetType().GetProperty("Result")!.GetValue(task)!;
    }
}
