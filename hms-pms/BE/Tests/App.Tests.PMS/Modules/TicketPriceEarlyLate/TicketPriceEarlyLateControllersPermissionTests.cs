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

namespace App.Tests.PMS.Modules.TicketPriceEarlyLate;

/// <summary>Quyền màn «Phụ phí đến sớm và về muộn»: xem = Index, lưu cả bảng = Edit (bớt mốc phải có thêm Delete), xoá bảng = Delete.</summary>
public sealed class TicketPriceEarlyLateControllersPermissionTests
{
    private const int UserId = 7;

    /// <summary>Mỗi action đúng MỘT quyền và không thiếu / thừa action.</summary>
    [Fact]
    public void BangQuyen_TicketPriceEarlyLate() => ControllerPermissionMap.AssertMatches(typeof(TicketPriceEarlyLateController), new()
    {
        ["GetBoard"] = "Index",
        ["SaveTable"] = "Edit",
        ["DeleteTable"] = "Delete",
    });

    /// <summary>Quyền bỏ mốc đọc ở MÁY CHỦ (<c>PermissionFilter.Holds</c>) và truyền đúng kết quả xuống dịch vụ — không hằng <c>true</c>, không lấy quyền Edit thay.</summary>
    /// <param name="expected">Dịch vụ phải nhận.</param>
    /// <param name="permissions">Quyền người gọi giữ.</param>
    /// <returns>Tác vụ.</returns>
    [Theory]
    [InlineData(true, "TicketPriceEarlyLate/Edit", "TicketPriceEarlyLate/Delete")]
    [InlineData(false, "TicketPriceEarlyLate/Edit")]
    [InlineData(false, "TicketPriceEarlyLate/Edit", "TicketPriceEarlyLate/Index", "RoomType/Delete")]
    public async Task SaveTable_TruyenDungQuyenXoa_XuongDichVu(bool expected, params string[] permissions)
    {
        var service = new Mock<ITicketPriceEALCheckInService>();
        service.Setup(x => x.SaveTableAsync(It.IsAny<SaveTicketPriceEALTableCommand>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(APIResponseWith<TicketPriceEALTableDTO>.StatusOk(new TicketPriceEALTableDTO()));
        var users = new Mock<IAuthorizedUserResolver>();
        users.Setup(x => x.GetRoleActionHashes(UserId, "lt", 1)).Returns(permissions.Select(p => UtilityFunction.Md5Hash(p.ToLower())).ToList());
        var http = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sid, UserId.ToString())], "jwt")) };
        http.Request.Headers["RoleCode"] = "lt-1";
        var controller = new TicketPriceEarlyLateController(service.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = http },
        };

        await controller.SaveTable(new SaveTicketPriceEALTableCommand(), users.Object, CancellationToken.None);

        service.Verify(x => x.SaveTableAsync(It.IsAny<SaveTicketPriceEALTableCommand>(), expected, It.IsAny<CancellationToken>()), Times.Once);
    }
}
