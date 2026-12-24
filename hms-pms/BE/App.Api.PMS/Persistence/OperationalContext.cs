using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;
using PTCore.Host.Persistence;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.ReportCenter.Persistence;
using PTCore.Persistence.Base;

namespace App.Api.PMS.Persistence;

/// <summary>
/// DbContext của vai trò <b>Operational</b> — chỉ bảng NGHIỆP VỤ của phần mềm (<c>App.Modules.PMS</c>) cộng bảng <c>adm.Log</c> của CHÍNH database này. Database Operational là một CSDL riêng, nên:
/// <list type="bullet">
/// <item>Giao dịch nghiệp vụ và dòng nhật ký của nó nằm cùng database — dịch vụ của PMS đăng ký bằng <c>AddRoleService</c> nên nhận <c>ITransactionExecutor</c> / <c>ILogService</c> / <c>IBatchActionExecutor</c> gắn vai trò.</item>
/// <item>KHÔNG có bảng lõi (người dùng, đơn vị, phân quyền…): module PMS tra chúng qua dịch vụ của lõi, không join chéo database.</item>
/// <item>Chuỗi kết nối khai ở <c>.env</c> như Core (<c>ConnectionStrings__OperationalConnection</c>; tùy chọn <c>…OperationalReadConnection</c>), xác định một lần lúc khởi động.</item>
/// </list>
/// Quy tắc model toàn cục dùng chung với <see cref="CoreDbContext"/> (<see cref="GlobalModelRules"/>). Thêm bảng = khai <c>DbSet</c> ở <see cref="IPmsDbContext"/> + <c>IEntityTypeConfiguration</c> + DDL.
/// <para><b>Điểm chặn trung tâm theo khách sạn (H1, A-84):</b> kế thừa <see cref="HotelScopedDbContext"/> — entity cài <c>IHotelScoped</c> / <c>ISharedOrHotelScoped</c> tự có bộ lọc truy vấn theo khách sạn của request, <c>HotelId</c> là concurrency token và mọi lần lưu
/// được kiểm (xem lớp nền). Context chạy trong POOL (<c>AddRoleDbContext</c> → <c>AddDbContextPool</c>) nên KHÔNG thêm tham số constructor ngoài options; khách sạn của request lấy qua <c>IHttpContextAccessor</c> ở lớp nền.</para>
/// </summary>
public class OperationalContext
    : HotelScopedDbContext,
      IPmsDbContext,
      IAuditLogDbContext,
      IReportCenterDbContext,
      IUnitOfWork,
      IDbContext
{
    /// <summary>
    /// Hàm làm gì: khởi tạo DbContext Operational. Tham số: <paramref name="options"/> — tuỳ chọn EF do DI cấp. Trả về: không. Tác dụng phụ: lưu <paramref name="options"/> vào <see cref="ContextOptions"/>; chưa mở kết nối.
    /// </summary>
    /// <param name="options">Tuỳ chọn EF của <see cref="OperationalContext"/>.</param>
    public OperationalContext(DbContextOptions<OperationalContext> options) : base(options)
    {
        ContextOptions = options;
    }

    /// <summary>Options lúc tạo — đọc ở <see cref="OnModelCreating"/> mà không chạm service provider giữa lúc dựng model.</summary>
    protected DbContextOptions ContextOptions { get; }

    /// <summary>
    /// Hàm làm gì: dựng mô hình EF — nạp cấu hình <c>adm.Log</c> (assembly AuditLog), cấu hình thực thể của module PMS, rồi áp quy tắc model toàn cục.
    /// Tham số: <paramref name="builder"/> — bộ dựng mô hình. Trả về: không. Tác dụng phụ: thêm cấu hình thực thể vào <paramref name="builder"/>.
    /// </summary>
    /// <param name="builder">Bộ dựng mô hình EF.</param>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // adm.Log của database này (nhật ký đi theo dữ liệu) — assembly AuditLog chỉ khai LogConfiguration.
        builder.ApplyConfigurationsFromAssembly(typeof(IAuditLogDbContext).Assembly);
        builder.ApplyConfigurationsFromAssembly(typeof(IPmsDbContext).Assembly);
        // Bảng quản lý báo cáo (adm.Report*) của module lõi.
        builder.ApplyConfigurationsFromAssembly(typeof(IReportCenterDbContext).Assembly);

        GlobalModelRules.Apply(builder);

        // CUỐI CÙNG (sau khi nạp mọi cấu hình entity): bộ lọc theo khách sạn + concurrency token HotelId cho entity IHotelScoped / ISharedOrHotelScoped (A-84 mục 1).
        ApplyHotelScope(builder);
    }

    /// <summary>
    /// Hàm làm gì: lưu mọi thay đổi đang chờ (hợp đồng <see cref="IUnitOfWork"/>). Tham số: <paramref name="cancellationToken"/> — huỷ thao tác. Trả về: luôn <c>true</c> khi lưu xong.
    /// Tác dụng phụ: ghi vào CSDL Operational — qua <see cref="HotelScopedDbContext"/> nên mọi entity có phạm vi khách sạn được kiểm trước khi lưu.
    /// </summary>
    /// <param name="cancellationToken">Mã thông báo huỷ.</param>
    /// <returns><c>true</c> khi lưu xong.</returns>
    public async Task<bool> SaveEntitiesAsync(CancellationToken cancellationToken = default)
    {
        _ = await SaveChangesAsync(cancellationToken);
        return true;
    }
}
