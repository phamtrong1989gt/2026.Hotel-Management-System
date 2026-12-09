using System.IdentityModel.Tokens.Jwt;
using System.Reflection;
using System.Security.Claims;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.RoomPlan;

/// <summary>
/// Gate kiến trúc + hành vi (Reservation decisions #106 mục 4 / #107 mục 6; RoomPlan decisions #11 ĐỔI 2026-12-04): Tạo đơn từ Sơ đồ phòng (K02 <c>RoomPlan/CreateReservation</c>) đọc quyền giá tay
/// <c>Reservation/SetManualPrice</c> ở MÁY CHỦ bằng <c>PermissionFilter.Holds</c> và TRUYỀN KẾT QUẢ xuống dịch vụ (không hằng <c>true</c>, không đọc mã cũ <c>M05-F04-SET_MANUAL_PRICE</c>).
/// Khuôn như <c>ReservationDot2ArchitectureTests.ActionCoMaNhayCamGanThamSo_NhanBoDocQuyenTuDichVu</c> (tham số <c>IAuthorizedUserResolver</c> [FromServices]) + gọi action THẬT với HttpContext giả
/// (khuôn <c>ShiftDefinitionImportPermissionTests</c>): có quyền ⇒ dịch vụ nhận <c>true</c>; thiếu quyền (dù có <c>RoomPlan/CreateReservation</c>, <c>Reservation/Create</c>) ⇒ <c>false</c>.
/// THÊM 2026-12-08 (R-05-04-38): quyền ghi tiền cọc = <c>Reservation/Create</c>, đọc cùng cách và truyền xuống dịch vụ.
/// Đột biến (bản sao ngoài cây git): đổi đối số thành <c>true</c> ⇒ ca «thiếu quyền» ĐỎ; đổi mã thành <c>"Create"</c> ⇒ ca «có quyền» ĐỎ.
/// </summary>
public sealed class RoomPlanManualPricePermissionTests
{
    private const int UserId = 7;

    private static (RoomPlanController Controller, Mock<IRoomPlanService> Service) NewController()
    {
        var service = new Mock<IRoomPlanService>();
        service.Setup(x => x.CreateReservation(It.IsAny<CreateReservationByRoomCommand>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(APIResponseWith<ReservationSaveResultDTO>.StatusOk(new ReservationSaveResultDTO()));
        var http = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sid, UserId.ToString())], "jwt")) };
        http.Request.Headers["RoleCode"] = "lt-1";
        return (new RoomPlanController(service.Object) { ControllerContext = new ControllerContext { HttpContext = http } }, service);
    }

    private static IAuthorizedUserResolver Holding(params string[] permissions)
    {
        var users = new Mock<IAuthorizedUserResolver>();
        users.Setup(x => x.GetRoleActionHashes(UserId, "lt", 1)).Returns(permissions.Select(p => UtilityFunction.Md5Hash(p.ToLower())).ToList());
        return users.Object;
    }

    [Fact]
    public void CreateReservation_NhanBoDocQuyenTuDichVu_KhongCoThamSoQuyenTuClient()
    {
        var method = typeof(RoomPlanController).GetMethod(nameof(RoomPlanController.CreateReservation), BindingFlags.Public | BindingFlags.Instance)!;
        method.GetParameters().Should().Contain(p => p.ParameterType == typeof(IAuthorizedUserResolver) && p.GetCustomAttribute<FromServicesAttribute>() != null,
            "quyền giá tay kiểm ở MÁY CHỦ bằng PermissionFilter.Holds (Reservation decisions #33 / #106 mục 4)");
        method.GetParameters().Should().NotContain(p => p.ParameterType == typeof(bool), "client không được tự khai có quyền");
    }

    [Theory]
    [InlineData(true, "RoomPlan/CreateReservation", "Reservation/SetManualPrice")]
    [InlineData(false, "RoomPlan/CreateReservation")]
    [InlineData(false, "RoomPlan/CreateReservation", "Reservation/Create", "RoomPlan/SetManualPrice")]
    public async Task CreateReservation_TruyenDungKetQuaQuyenSetManualPrice_XuongDichVu(bool expected, params string[] permissions)
    {
        var (controller, service) = NewController();

        await controller.CreateReservation(new CreateReservationByRoomCommand { RequestId = "rp-mp" }, Holding(permissions), CancellationToken.None);

        service.Verify(x => x.CreateReservation(It.IsAny<CreateReservationByRoomCommand>(), expected, It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once,
            "dịch vụ nhận ĐÚNG kết quả PermissionFilter.Holds(…, \"Reservation\", \"SetManualPrice\") — không hằng true");
    }

    [Theory]
    [InlineData(true, "RoomPlan/CreateReservation", "Reservation/Create")]
    [InlineData(false, "RoomPlan/CreateReservation")]
    [InlineData(false, "RoomPlan/CreateReservation", "Reservation/Index", "Reservation/SetManualPrice", "RoomPlan/Create")]
    public async Task CreateReservation_TruyenDungKetQuaQuyenTaoDon_ChoTienCoc(bool expected, params string[] permissions)
    {
        var (controller, service) = NewController();

        await controller.CreateReservation(new CreateReservationByRoomCommand { RequestId = "rp-dep" }, Holding(permissions), CancellationToken.None);

        service.Verify(x => x.CreateReservation(It.IsAny<CreateReservationByRoomCommand>(), It.IsAny<bool>(), expected, It.IsAny<CancellationToken>()), Times.Once,
            "tiền cọc chỉ ghi được khi người gọi giữ Reservation/Create — không hằng true");
    }
}
