using System.IdentityModel.Tokens.Jwt;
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
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.TicketPriceForHour;

/// <summary>Bảng quyền R67 của <c>TicketPriceForHourController</c> (api.yaml; A-09): đọc = Index, lưu bảng / lưu tham số = Edit, xoá bảng = Delete; lưu mà BỎ mốc đòi thêm Delete (R-04-02-43).</summary>
public sealed class TicketPriceForHourControllersPermissionTests
{
    private const int UserId = 7;

    /// <summary>Mỗi action đúng MỘT quyền và không thiếu / thừa action.</summary>
    [Fact]
    public void BangQuyen_TicketPriceForHour() => ControllerPermissionMap.AssertMatches(typeof(TicketPriceForHourController), new()
    {
        ["GetBoard"] = "Index",
        ["SaveTable"] = "Edit",
        ["DeleteTable"] = "Delete",
        ["GetSetting"] = "Index",
        ["SaveSetting"] = "Edit",
    });

    /// <summary>Quyền bỏ mốc đọc ở MÁY CHỦ (<c>PermissionFilter.Holds</c>) và truyền đúng kết quả xuống dịch vụ — không hằng <c>true</c>, không lấy quyền Edit thay.</summary>
    /// <param name="expected">Dịch vụ phải nhận.</param>
    /// <param name="permissions">Quyền người gọi giữ.</param>
    /// <returns>Tác vụ.</returns>
    [Theory]
    [InlineData(true, "TicketPriceForHour/Edit", "TicketPriceForHour/Delete")]
    [InlineData(false, "TicketPriceForHour/Edit")]
    [InlineData(false, "TicketPriceForHour/Edit", "TicketPriceForHour/Index", "RoomType/Delete")]
    public async Task SaveTable_TruyenDungQuyenXoa_XuongDichVu(bool expected, params string[] permissions)
    {
        var service = new Mock<ITicketPriceForHourService>();
        service.Setup(x => x.SaveTableAsync(It.IsAny<SaveTicketPriceForHourTableCommand>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(APIResponseWith<TicketPriceForHourTableDTO>.StatusOk(new TicketPriceForHourTableDTO()));
        var users = new Mock<IAuthorizedUserResolver>();
        users.Setup(x => x.GetRoleActionHashes(UserId, "lt", 1)).Returns(permissions.Select(p => UtilityFunction.Md5Hash(p.ToLower())).ToList());
        var http = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sid, UserId.ToString())], "jwt")) };
        http.Request.Headers["RoleCode"] = "lt-1";
        var controller = new TicketPriceForHourController(service.Object, Mock.Of<ITicketPriceHourSettingService>())
        {
            ControllerContext = new ControllerContext { HttpContext = http },
        };

        await controller.SaveTable(new SaveTicketPriceForHourTableCommand(), users.Object, CancellationToken.None);

        service.Verify(x => x.SaveTableAsync(It.IsAny<SaveTicketPriceForHourTableCommand>(), expected, It.IsAny<CancellationToken>()), Times.Once);
    }
}
