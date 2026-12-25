using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Controllers;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// ĐỢT 3 (A-136): quyền của bốn endpoint mới ở tệp partial <c>FolioController.Ops.cs</c> theo tệp luồng §3 (K14 <c>Folio/PostRoomCharge</c> cho xem trước + Commit · M7 là thao tác con của K13 ⇒ <c>Folio/PostService</c> · K19 <c>Folio/Adjust</c>),
/// không mang mã chức năng khác (<c>controller</c> trống = Folio); và nối dây DI: các phụ thuộc TUỲ CHỌN mới của <see cref="FolioService"/> đều có đăng ký trong <c>AddPmsModule</c> (thiếu ⇒ DI truyền null, máy chủ báo «chưa cấu hình»).
/// Bảng quyền đầy đủ của controller nằm ở <see cref="FolioControllerPermissionTests"/>.
/// </summary>
public sealed class FolioDot3PermissionTests
{
    private static readonly IServiceCollection Services = new ServiceCollection().AddPmsModule();

    [Theory]
    [InlineData("RoomChargePreview", "PostRoomCharge")]
    [InlineData("PostRoomCharge", "PostRoomCharge")]
    [InlineData("PostServiceByRoom", "PostService")]
    [InlineData("Adjust", "Adjust")]
    public void QuyenDot3_DungTepLuong_VaMaChucNangFolio(string endpoint, string permission)
    {
        var method = ControllerPermissionMap.Endpoints(typeof(FolioController)).Single(x => x.Name == endpoint);
        ControllerPermissionMap.PermissionOf(method).Should().Be(permission);
        ControllerPermissionMap.ScreenOf(method).Should().BeNull("mã chức năng = controller Folio (R74), không mượn mã khác");
    }

    [Theory]
    [InlineData(typeof(IBatchOperationRepository))]
    [InlineData(typeof(IBatchOperationItemRepository))]
    [InlineData(typeof(IHourPriceLookup))]
    [InlineData(typeof(IEarlyLatePriceLookup))]
    [InlineData(typeof(IReservationRoomPriceRepository))]
    [InlineData(typeof(IFloorRepository))]
    [InlineData(typeof(IPartnerReceiptAllocationCheck))]
    [InlineData(typeof(IPartnerDebtCancelCheck))]
    public void PhuThuocTuyChonDot3_DaDangKy(Type service)
        => Services.Should().Contain(x => x.ServiceType == service && !x.IsKeyedService, $"{service.Name} là tham số tuỳ chọn của FolioService — không đăng ký thì DI truyền null");
}
