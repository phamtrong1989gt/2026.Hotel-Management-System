using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Controllers;
using App.Tests.PMS.Modules.Room;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.Complaint;

/// <summary>Bảng quyền của <c>ComplaintController</c> (R67 / R74; DEV CHỐT 7, A-116): đọc Index / Detail; ghi theo tệp luồng §3 — Create (K51) · Start (K52 + phân công) · Resolve (K53) · Reopen (K54) · Compensate (K55 + gắn / gỡ gắn) · Edit (R67); KHÔNG Delete / Export / Import.</summary>
public sealed class ComplaintControllerPermissionTests
{
    [Fact]
    public void BangQuyen_Complaint() => ControllerPermissionMap.AssertMatches(typeof(ComplaintController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",
        ["Summary"] = "Index",
        ["SearchReservations"] = "Index",
        ["ReservationOptions"] = "Index",           // ô «Phòng / đơn» (R-13-01-5)
        ["GetReservation"] = "Index",
        ["CategoryOptions"] = "Index",
        ["SearchAssignees"] = "Index",
        ["GetById"] = "Detail",
        ["CreateComplaint"] = "Create",            // K51
        ["Edit"] = "Edit",                          // R67
        ["Assign"] = "Start",                       // thao tác con của K52 (A-38)
        ["Start"] = "Start",                        // K52
        ["Resolve"] = "Resolve",                    // K53
        ["Reopen"] = "Reopen",                      // K54
        ["Compensate"] = "Compensate",              // K55
        ["GetCompensationContext"] = "Compensate",
        ["CompensationCandidates"] = "Compensate",
        ["RefundCandidates"] = "Compensate",
        ["LinkCompensation"] = "Compensate",
        ["UnlinkCompensation"] = "Compensate",
        ["LinkRefund"] = "Compensate",
        ["UnlinkRefund"] = "Compensate",
    });

    /// <summary>R-13-04-17 (mặc định bảo mật, chờ dev chốt): <c>SearchPaged</c> chỉ cần <c>Index</c>, nhưng cột «Nội dung» chỉ có dữ liệu khi vai trò đang chọn giữ thêm <c>Detail</c>.</summary>
    [Theory]
    [InlineData(true, "Phòng ồn")]
    [InlineData(false, "")]
    public async Task SearchPaged_NoiDungTheoQuyenDetail(bool detail, string expected)
    {
        using var rig = new ComplaintRig();
        rig.SeedComplaint(1, rig.Reservation, rig.Category, description: "Phòng ồn");
        var http = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sid, ComplaintRig.Owner.ToString())])) };
        http.Request.Headers["RoleCode"] = $"letan-{RoomServiceRig.Dept1}";
        var controller = new ComplaintController(rig.Request().Service) { ControllerContext = new ControllerContext { HttpContext = http } };

        var page = await controller.SearchPaged(new ComplaintSearchPagedCommand { PageIndex = 1, PageSize = 20 }, new FakeComplaintDetailRight(detail), CancellationToken.None);

        page.Data.Single().Description.Should().Be(expected);
    }
}
