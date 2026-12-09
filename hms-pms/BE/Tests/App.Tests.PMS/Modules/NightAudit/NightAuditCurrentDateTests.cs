using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>
/// Phần ĐỌC của F-11-01 (<c>CurrentDate</c> + VW-01; R-11-01-14…18, 24) — chạy <see cref="INightAuditService"/> THẬT lấy từ đăng ký của <c>AddPmsModule</c> trên repository có phạm vi H1:
/// dấu của số ngày chênh, khách sạn chưa có dòng, cô lập giữa hai khách sạn, đơn vị chưa gán khách sạn.
/// </summary>
public sealed class NightAuditCurrentDateTests : IDisposable
{
    private const int DepartmentA = 21;
    private const int DepartmentB = 22;

    private readonly NightAuditRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private static DateTime Today => NightAuditDateRules.ClockDate();

    /// <summary>Tạo khách sạn bằng K77 thật (bên nhận EV-18 ghi dòng ngày hệ thống).</summary>
    private async Task<int> HotelAsync(string code, int departmentId, DateTime startDate)
    {
        using var request = _rig.Request();
        var created = await request.CreateHotelAsync(code, departmentId, startDate);
        created.Status.Should().BeTrue(created.Message);
        return created.Data!.Id;
    }

    [Theory]
    [InlineData(-3, 3)]    // ngày hệ thống TRỄ ⇒ dương
    [InlineData(0, 0)]
    [InlineData(1, -1)]    // ngày hệ thống VƯỢT ngày đồng hồ ⇒ âm
    public async Task LagDays_BangNgayDongHoTruNgayHeThong(int startOffset, int expectedLag)
    {
        var hotelId = await HotelAsync("KS01", DepartmentA, Today.AddDays(startOffset));
        using var request = _rig.Request(DepartmentA, new() { [DepartmentA] = hotelId });

        var response = await request.NightAudit.GetCurrentDate();

        response.Status.Should().BeTrue(response.Message);
        var data = response.Data!;
        data.HotelId.Should().Be(hotelId);
        data.HotelCode.Should().Be("KS01");
        data.HotelName.Should().Be("Khach san KS01");
        data.HasBusinessDate.Should().BeTrue();
        data.BusinessDate.Should().Be(Today.AddDays(startOffset));
        data.ClockDate.Should().Be(Today);
        data.LagDays.Should().Be(expectedLag);
    }

    [Fact]
    public async Task ChuaCoDong_ThanhCongVoiCoRong_KemCauThongBao()
    {
        var hotelId = await HotelAsync("KS01", DepartmentA, Today);
        _rig.Execute("DELETE FROM \"TimeSystem\"");   // khách sạn tạo trước khi có bên nhận — không nạp bù (dev chốt 3)
        using var request = _rig.Request(DepartmentA, new() { [DepartmentA] = hotelId });

        var response = await request.NightAudit.GetCurrentDate();

        response.Status.Should().BeTrue("chưa có ngày hệ thống KHÔNG phải lỗi nạp (R-11-01-17)");
        response.Message.Should().Be("Khách sạn chưa có ngày hệ thống");
        response.Data!.HasBusinessDate.Should().BeFalse();
        response.Data.BusinessDate.Should().BeNull();
        response.Data.LagDays.Should().BeNull();
        response.Data.ClockDate.Should().Be(Today);
        (await request.TimeSystemView.GetAsync()).Should().BeNull("VW-01 không trả dòng nào cho khách sạn chưa khởi tạo");
    }

    [Fact]
    public async Task VaiTroKhachSanNao_ChiThayDongCuaKhachSanDo()
    {
        var a = await HotelAsync("KS01", DepartmentA, Today.AddDays(-3));   // dòng của A đứng TRƯỚC trong bảng
        var b = await HotelAsync("KS02", DepartmentB, Today);
        var map = new Dictionary<int, int> { [DepartmentA] = a, [DepartmentB] = b };

        using (var roleB = _rig.Request(DepartmentB, map))
        {
            var view = await roleB.TimeSystemView.GetAsync();
            view!.HotelId.Should().Be(b);
            view.Date.Should().Be(Today, "không lấy dòng của khách sạn A (R-11-01-16)");
            (await roleB.NightAudit.GetCurrentDate()).Data!.BusinessDate.Should().Be(Today);
        }

        _rig.Execute($"DELETE FROM \"TimeSystem\" WHERE HotelId = {a}");
        using var roleA = _rig.Request(DepartmentA, map);

        var response = await roleA.NightAudit.GetCurrentDate();

        response.Data!.HotelId.Should().Be(a);
        response.Data.HasBusinessDate.Should().BeFalse("chỉ còn dòng của khách sạn B — vai trò khách sạn A không được thấy");
        response.Data.BusinessDate.Should().BeNull();
    }

    [Fact]
    public async Task DonViChuaGanKhachSan_KhongTraDuLieu_GhiViPhamPhamVi()
    {
        await HotelAsync("KS01", DepartmentA, Today);
        using var request = _rig.Request(departmentId: 99);

        var response = await request.NightAudit.GetCurrentDate();

        response.Status.Should().BeFalse();
        response.Data.Should().BeNull();
        request.HotelContext.Violation.Should().BeOfType<HotelContextRequiredException>("bộ lọc phạm vi đổi vi phạm này thành 400 HOTEL_NOT_ASSIGNED");
    }

    [Fact]
    public async Task KhachSanCuaVaiTroKhongDocDuoc_TraCauKhongTonTaiCuaLoi()
    {
        using var request = _rig.Request(DepartmentA, new() { [DepartmentA] = 999 });

        var response = await request.NightAudit.GetCurrentDate();

        response.Status.Should().BeFalse();
        response.Message.Should().Be(ResponseMessages.NotFound);
    }

    [Fact]
    public void DangKyThat_DichVuVaVW01_MoiThuMotBan_Scoped()
    {
        var module = new ServiceCollection().AddPmsModule();

        var service = module.Should().ContainSingle(d => d.ServiceType == typeof(INightAuditService)).Subject;
        (service.ImplementationType ?? service.ImplementationFactory as object).Should().NotBeNull();   // đợt 2: AddRoleService (dịch vụ GHI) — đăng ký bằng hàm dựng theo vai trò
        service.Lifetime.Should().Be(ServiceLifetime.Scoped);
        var view = module.Should().ContainSingle(d => d.ServiceType == typeof(ITimeSystemView)).Subject;
        view.ImplementationType.Should().Be(typeof(TimeSystemView));
        view.Lifetime.Should().Be(ServiceLifetime.Scoped);
    }
}
