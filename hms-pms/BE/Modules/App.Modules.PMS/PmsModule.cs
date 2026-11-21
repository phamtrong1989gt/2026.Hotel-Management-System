using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Application;
using PTCore.Domain.SeedWork;
using PTCore.Modules.Category.Application;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS;

/// <summary>
/// Module registrar — nghiệp vụ của phần mềm PMS (database vai trò Operational, ca B). Mỗi entity mới: thêm repository (<c>AddRoutedRepository</c>) + dịch vụ (<c>AddRoleService</c>, + cache danh mục nếu có) ở đây — xem <c>README.md</c>.
/// Hiện có: hợp đồng bắt buộc của lõi (<see cref="IDepartmentUsageChecker"/>) + MOD-01 · F-01-02 Hạng khách (<c>GuestClass</c>) + MOD-01 · F-01-03 Đơn vị tính (<c>MeasureUnit</c>, entity <c>Unit</c>)
/// + mô hình chỉ đọc <c>Customer</c> (MOD-03), <c>Product</c> · <c>Service</c> (MOD-02) — luật B1–B2.
/// </summary>
public static class PmsModule
{
    /// <summary>
    /// Hàm làm gì: đăng ký toàn bộ module nghiệp vụ PMS vào DI — hợp đồng bắt buộc của lõi (<see cref="IDepartmentUsageChecker"/>: <c>DepartmentService</c> của module Category xin nó để chặn xóa đơn vị còn được tham chiếu;
    /// chưa có bảng nào của phần mềm tham chiếu đơn vị nên bản cài <see cref="PmsDepartmentUsage"/> trả rỗng), registry danh mục <c>categoryData</c>, và repository + dịch vụ của từng entity.
    /// Tham số: <paramref name="services"/> — bộ đăng ký DI. Trả về: chính <paramref name="services"/> để nối lệnh. Tác dụng phụ: thêm dịch vụ vào DI.
    /// </summary>
    /// <param name="services">Bộ đăng ký DI.</param>
    /// <returns>Chính <paramref name="services"/> để nối lệnh.</returns>
    public static IServiceCollection AddPmsModule(this IServiceCollection services)
    {
        services.AddScoped<IDepartmentUsageChecker, PmsDepartmentUsage>();

        // ── Registry danh mục (1 / module): tự dò [CategorySql] trong namespace Domain → categoryData.GuestClasses, Units ──
        services.AddScoped<IModuleCategoryRegistry, PmsCategoryRegistry>();

        // ── MOD-01 · F-01-02 Hạng khách (GuestClass) ── repository gắn route + dịch vụ nhận ILogService / ITransactionExecutor của Operational + cache danh mục ĐÓNG (bản mở của Platform nhận context Core)
        services.AddRoutedRepository<IGuestClassRepository, GuestClassRepository>(RepositoryRole.Operational);
        services.AddRoleService<IGuestClassService, GuestClassService>(RepositoryRole.Operational);
        AddOperationalCategoryCache<GuestClass>(services);

        // ── MOD-03 Khách hàng (Customer) — CHỈ model + repository (luật B1–B2): GuestClass đếm Customer.GuestClassId; dịch vụ / controller do module Khách hàng sinh sau ──
        services.AddRoutedRepository<ICustomerRepository, CustomerRepository>(RepositoryRole.Operational);

        // ── MOD-01 · F-01-03 Đơn vị tính (MeasureUnit; entity gốc Unit) ── cùng khuôn GuestClass: repository gắn route + dịch vụ + cache danh mục ĐÓNG (categoryData.Units)
        services.AddRoutedRepository<IUnitRepository, UnitRepository>(RepositoryRole.Operational);
        services.AddRoleService<IUnitService, UnitService>(RepositoryRole.Operational);
        AddOperationalCategoryCache<Unit>(services);

        // ── MOD-02 Sản phẩm (Product) · Dịch vụ (Service) — CHỈ model + repository (luật B1–B2): MeasureUnit đếm Product.UnitId / Service.UnitId (DC-12); dịch vụ / controller do module Sản phẩm / Dịch vụ sinh sau ──
        services.AddRoutedRepository<IProductRepository, ProductRepository>(RepositoryRole.Operational);
        services.AddRoutedRepository<IServiceRepository, ServiceRepository>(RepositoryRole.Operational);

        return services;
    }

    /// <summary>
    /// Hàm làm gì: đăng ký ĐÓNG <see cref="ICategoryCacheService{T}"/> cho một entity danh mục của module trên database Operational. Tham số: <paramref name="services"/> — bộ đăng ký DI.
    /// Trả về: không. Tác dụng phụ: thêm <see cref="CategoryCacheService{T}"/> vai trò Operational vào DI.
    /// </summary>
    /// <typeparam name="TEntity">Entity danh mục có <c>[CategorySql]</c>.</typeparam>
    /// <param name="services">Bộ đăng ký DI.</param>
    private static void AddOperationalCategoryCache<TEntity>(IServiceCollection services) where TEntity : class, IAggregateRoot
        => services.AddRoleService<ICategoryCacheService<TEntity>, CategoryCacheService<TEntity>>(RepositoryRole.Operational);
}
