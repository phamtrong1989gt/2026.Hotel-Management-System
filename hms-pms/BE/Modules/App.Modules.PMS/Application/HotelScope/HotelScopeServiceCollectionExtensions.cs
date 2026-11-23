using App.Modules.PMS.Domain.HotelScope;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace App.Modules.PMS.Application.HotelScope;

/// <summary>Đăng ký DI của hạ tầng ngữ cảnh khách sạn H1 (A-82 mục 8, A-83).</summary>
public static class HotelScopeServiceCollectionExtensions
{
    /// <summary>
    /// Hàm làm gì: đăng ký ngữ cảnh khách sạn: <see cref="HotelContext"/> + <see cref="IHotelContext"/> (scoped, CÙNG một thể hiện trong request), bộ lọc <see cref="HotelScopeViolationFilter"/> (toàn cục, đổi vi phạm thành 403 / 400)
    /// và bản mặc định <see cref="NotConfiguredHotelResolver"/> của <see cref="IHotelResolver"/> bằng <c>TryAdd</c> (module Hotel #7 đăng ký bản thật trước hoặc sau đều thắng). Gọi nhiều lần là an toàn (không thêm bộ lọc hai lần).
    /// Tham số: <paramref name="services"/> — bộ đăng ký DI. Trả về: chính <paramref name="services"/>. Tác dụng phụ: thêm dịch vụ + bộ lọc MVC.
    /// </summary>
    /// <param name="services">Bộ đăng ký DI.</param>
    /// <returns>Chính <paramref name="services"/> để nối lệnh.</returns>
    public static IServiceCollection AddHotelScope(this IServiceCollection services)
    {
        if (!services.Any(d => d.ServiceType == typeof(IHotelContext)))
        {
            services.AddScoped<HotelContext>();
            services.AddScoped<IHotelContext>(sp => sp.GetRequiredService<HotelContext>());
            services.Configure<MvcOptions>(options => options.Filters.Add<HotelScopeViolationFilter>());
        }
        services.TryAddScoped<IHotelResolver, NotConfiguredHotelResolver>();
        return services;
    }
}
