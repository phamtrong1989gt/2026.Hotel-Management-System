using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.RoomChange;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.Modules.Hotel;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using PTCore.Application;
using PTCore.Application.Mapping;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Persistence;
using PTCore.Persistence.Sources;
using Rig = App.Tests.PMS.Modules.Reservation.ReservationRig;

namespace App.Tests.PMS.Modules.RoomChange;

/// <summary>
/// Nối dây «tồn phòng» (đề bài 2026-12-26; PmsModule): phần mềm KHÔNG bật <c>ValidateOnBuild</c> nên thiếu đăng ký chỉ lộ lúc chạy — test dựng DI THẬT từ <c>AddPmsModule</c> và lấy ra <see cref="IRoomStockLock"/> + <see cref="IRoomChangeGate"/>;
/// ba dịch vụ ghi (đăng ký theo vai trò Operational) nhận khoá qua hàm dựng; cộng một gate quét nguồn canh «sáu tệp ghi ở Phòng / Loại phòng / Khoá phòng đều gọi <c>_stockLock.LockAsync(</c>» — bỏ dòng khoá ở một tệp là đỏ.
/// </summary>
public sealed class RoomStockWiringTests : IDisposable
{
    private static readonly IServiceCollection Module = new ServiceCollection().AddPmsModule();

    private readonly Rig _rig = new();
    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    public void Dispose()
    {
        _cache.Dispose();
        _rig.Dispose();
    }

    [Fact]
    public void KhoaTonPhong_DangKyDuyNhat_Scoped_BanThat()
    {
        var registration = Module.Where(d => d.ServiceType == typeof(IRoomStockLock)).Should().ContainSingle().Subject;
        registration.ImplementationType.Should().Be(typeof(RoomStockLock));
        registration.Lifetime.Should().Be(ServiceLifetime.Scoped, "cùng thể hiện ReservationRepository / DbContext với dịch vụ trong một request");
    }

    [Theory]
    [InlineData(typeof(IRoomService), typeof(RoomService))]
    [InlineData(typeof(IRoomTypeService), typeof(RoomTypeService))]
    [InlineData(typeof(IRoomBlockService), typeof(RoomBlockService))]
    public void BaDichVuGhi_DangKyTheoVaiTroOperational_VaNhanKhoaQuaHamDung(Type service, Type implementation)
    {
        Module.Where(d => d.ServiceType == typeof(RoleServiceRegistration) && d.ImplementationInstance is RoleServiceRegistration)
            .Select(d => (RoleServiceRegistration)d.ImplementationInstance!)
            .Should().ContainSingle(r => r.ServiceType == service && r.ImplementationType == implementation && r.Role == RepositoryRole.Operational);
        implementation.GetConstructors().Single().GetParameters().Select(p => p.ParameterType).Should().Contain(typeof(IRoomStockLock), "thiếu khoá thì lệnh làm giảm phòng bán đua với tạo đơn / xếp phòng");
    }

    [Fact]
    public void CongVaKhoa_NhanDungPhuThuoc()
    {
        typeof(ReservationRoomChangeGate).GetConstructors().Single().GetParameters().Select(p => p.ParameterType)
            .Should().Contain(typeof(IReservationAvailability), "hàm kiểm tồn chung").And.Contain(typeof(IHotelRepository)).And.Contain(typeof(IHotelContext));
        typeof(RoomStockLock).GetConstructors().Single().GetParameters().Select(p => p.ParameterType)
            .Should().BeEquivalentTo([typeof(IReservationRowLock), typeof(IHotelRepository), typeof(IHotelContext)], "ghép khoá SẴN CÓ của Đặt phòng — không tự viết khoá thứ hai");
    }

    [Fact]
    public async Task DiThat_LayDuocKhoaVaCong_DungBanThat()
    {
        var request = _rig.Request(Rig.Dept1);
        var services = new ServiceCollection().AddPmsModule();
        services.AddLogging();
        services.AddSingleton<IMemoryCache>(new MemoryCache(new MemoryCacheOptions()));
        services.AddScoped<DbContext>(_ => request.Db);
        services.AddScoped<IHotelContext>(_ => request.Hotel);
        services.AddSingleton<IMapper>(PTCoreMapping.CreateMapper(new PmsMappingProfile()));
        services.AddSingleton(new Mock<ICurrentUserService>().Object);
        services.AddSingleton<IUserMappingService>(new NoOpUserMappingService());
        services.AddSingleton(new Mock<IUserRepository>().Object);
        services.AddSingleton(new Mock<IUserRoleDepartmentRepository>().Object);

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        scope.ServiceProvider.GetRequiredService<IRoomStockLock>().Should().BeOfType<RoomStockLock>();
        scope.ServiceProvider.GetRequiredService<IRoomChangeGate>().Should().BeOfType<ReservationRoomChangeGate>();
        scope.ServiceProvider.GetRequiredService<IReservationAvailability>().Should().BeOfType<ReservationAvailability>();
    }

    // ───────────────────────── Gate quét nguồn: sáu tệp ghi đều có khoá ─────────────────────────

    private static string Source(string file) => File.ReadAllText(Path.Combine(ApplicationDir(), file));

    private static string ApplicationDir() => Path.Combine(global::App.Tests.PMS.RepoPaths.Be, "Modules", "App.Modules.PMS", "Application");

    [Theory]
    [InlineData("RoomService.cs", 2)]               // Sửa + Xoá
    [InlineData("RoomService.Batch.cs", 2)]         // Đổi loại + Ngừng sử dụng hàng loạt
    [InlineData("RoomTypeService.cs", 1)]           // Sửa (Sử dụng → Ngừng)
    [InlineData("RoomTypeService.Batch.cs", 1)]     // Ngừng sử dụng hàng loạt
    [InlineData("RoomBlockService.Write.cs", 2)]    // Khoá phòng + Gia hạn
    [InlineData("RoomBlockService.Batch.cs", 1)]    // Khoá hàng loạt
    public void SauTepGhi_DeuGoiKhoaTonPhong(string file, int minimum)
    {
        var text = Source(file);

        System.Text.RegularExpressions.Regex.Matches(text, @"^(?!\s*//).*_stockLock\.LockAsync\(", System.Text.RegularExpressions.RegexOptions.Multiline).Count
            .Should().BeGreaterThanOrEqualTo(minimum, $"{file} phải lấy khoá tồn trước khi kiểm / ghi lệnh làm giảm phòng bán (đề bài «tồn phòng» 2026-12-26)");
    }

    [Fact]
    public void DongKhoaPhong_KhongKhoa_VaCongKhongChayNgoaiGiaoDichOKhoaPhong()
    {
        var write = Source("RoomBlockService.Write.cs");
        // Mỗi mốc cắt chuỗi PHẢI có mặt: đổi tên hàm thì test báo rõ «không thấy mốc» thay vì ArgumentOutOfRange.
        const string closeMark = "public async Task<APIResponse<RoomBlockDTO>> CloseRoomBlock";
        const string createMark = "public async Task<APIResponse<RoomBlockSaveResultDTO>> CreateRoomBlock";
        const string extendMark = "public async Task<APIResponse<RoomBlockSaveResultDTO>> ExtendRoomBlock";
        var closeAt = write.IndexOf(closeMark, StringComparison.Ordinal);
        var createAt = write.IndexOf(createMark, StringComparison.Ordinal);
        var extendAt = write.IndexOf(extendMark, StringComparison.Ordinal);
        closeAt.Should().BeGreaterThan(-1, $"RoomBlockService.Write.cs phải còn hàm «{closeMark}» — đổi tên thì sửa mốc ở gate này");
        createAt.Should().BeGreaterThan(-1, $"RoomBlockService.Write.cs phải còn hàm «{createMark}»");
        extendAt.Should().BeGreaterThan(createAt, $"«{extendMark}» phải đứng sau hàm khoá phòng");

        var close = write[closeAt..];
        close.Should().NotContain("_stockLock", "đóng khoá làm TĂNG phòng bán — KHÔNG khoá (đề bài mục G)");

        var create = write[createAt..extendAt];
        var lockAt = create.IndexOf("_stockLock.LockAsync(", StringComparison.Ordinal);
        var transactionAt = create.IndexOf("ExecuteInTransactionAsync", StringComparison.Ordinal);
        var gateAt = create.IndexOf("RunBlockGateAsync(", StringComparison.Ordinal);
        lockAt.Should().BeGreaterThan(-1, "hàm khoá phòng phải gọi _stockLock.LockAsync(");
        transactionAt.Should().BeGreaterThan(-1, "hàm khoá phòng phải ghi trong ExecuteInTransactionAsync");
        gateAt.Should().BeGreaterThan(-1, "hàm khoá phòng phải gọi RunBlockGateAsync(");
        lockAt.Should().BeGreaterThan(transactionAt, "khoá lấy TRONG giao dịch ghi");
        gateAt.Should().BeGreaterThan(lockAt, "cổng chạy SAU khoá");
    }
}
