using System.Reflection;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Controllers;
using App.Tests.PMS.Modules.EInvoiceProvider;

namespace App.Tests.PMS.Modules.ChannelOrder;

/// <summary>
/// Canh «Áp dù hết phòng» (R-16-07-15): tham số bỏ qua kiểm số trống CHỈ cổng đơn kênh truyền được — lệnh công khai, giao diện dịch vụ và controller Đặt phòng không có.
/// </summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class ChannelReservationGatewayTests : IDisposable
{
    private readonly ChannelOrderRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task LenhTaoCongKhai_VanChanHetPhong()
    {
        var request = _rig.Rig.Request();

        var response = await request.Service.CreateReservation(_rig.Rig.Create(rooms: 3), true);

        response.Status.Should().BeFalse();
        response.Data!.ResultCode.Should().Be(ReservationRules.CodeNoRooms);
    }

    [Fact]
    public void ThamSoBoQua_KhongLoRaNgoaiCongDonKenh()
    {
        var assembly = typeof(ReservationService).Assembly;
        var override_ = assembly.GetType("App.Modules.PMS.Application.ChannelReservationOverride", true)!;
        override_.IsPublic.Should().BeFalse();
        var publicSignatures = new[] { typeof(IReservationService), typeof(ReservationController), typeof(ReservationService) }
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .SelectMany(m => m.GetParameters());
        publicSignatures.Should().NotContain(p => p.ParameterType == override_);
        assembly.GetTypes().Where(t => t.Namespace == typeof(CreateReservationCommand).Namespace && t.Name.Contains("Reservation", StringComparison.Ordinal))
            .SelectMany(t => t.GetProperties()).Should().NotContain(p => p.Name.Contains("SkipStock", StringComparison.OrdinalIgnoreCase) || p.Name.Contains("Overbook", StringComparison.OrdinalIgnoreCase));

        var writers = Directory.EnumerateFiles(Path.Combine(RepoPaths.Modules, "App.Modules.PMS"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .Where(f => File.ReadAllText(f).Contains("SkipStockCheck =", StringComparison.Ordinal))
            .Select(Path.GetFileName);
        writers.Should().Equal("ChannelReservationGateway.cs");
    }
}
