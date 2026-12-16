using System.IdentityModel.Tokens.Jwt;
using System.Reflection;
using System.Security.Claims;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PTCore.Application;
using PTCore.AspNetCore;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.EInvoice;

/// <summary>
/// «Ký và phát hành» (<c>SignIssue</c>) phải đi qua lớp mã hoá của lõi như mọi lệnh ghi: action KHÔNG được trả <see cref="IActionResult"/> (lớp mã hoá coi đó là kết quả thô và bỏ qua giải mã
/// thân yêu cầu ⇒ lệnh rỗng ⇒ 400 «Hoá đơn / Mã yêu cầu không được để trống» — lỗi thật bắt được khi chạy trên màn 2026-12-16). Quyền Sign kiểm THÊM trong thân (decisions #22) giữ nguyên: thiếu ⇒ 403.
/// </summary>
public sealed class EInvoiceSignIssueControllerTests
{
    private const int UserId = 7;
    private const string RoleCode = "letan";
    private const int Dept = 1;

    private static List<string> Hashes(params string[] permissions)
        => permissions.Select(p => UtilityFunction.Md5Hash(p.ToLower())).ToList();

    private static (EInvoiceController Controller, Mock<IEInvoiceService> Service, Mock<IAuditLogger> Audit, Mock<IAuthorizedUserResolver> Users, DefaultHttpContext Http) Build(params string[] held)
    {
        var service = new Mock<IEInvoiceService>();
        service.Setup(s => s.SignIssue(It.IsAny<EInvoiceSignCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new APIResponse<EInvoiceWriteResultDTO> { Status = true });
        var users = new Mock<IAuthorizedUserResolver>();
        users.Setup(u => u.GetRoleActionHashes(UserId, RoleCode, Dept)).Returns(Hashes(held));
        var audit = new Mock<IAuditLogger>();
        var http = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sid, UserId.ToString())])) };
        http.Request.Headers["RoleCode"] = $"{RoleCode}-{Dept}";
        var controller = new EInvoiceController(service.Object, new Mock<IExportService>().Object, new Mock<IEInvoiceTaxLookupService>().Object)
        {
            ControllerContext = new ControllerContext { HttpContext = http },
        };
        return (controller, service, audit, users, http);
    }

    [Fact]
    public async Task SignIssue_GiuQuyenSign_ChayDichVuVaTraKetQuaDangApiResponse()
    {
        var (controller, service, audit, users, http) = Build("EInvoice/Issue", "EInvoice/Sign");

        var result = await controller.SignIssue(new EInvoiceSignCommand { RequestId = "r1", Id = 5 }, users.Object, audit.Object, CancellationToken.None);

        result.Status.Should().BeTrue();
        http.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
        service.Verify(s => s.SignIssue(It.Is<EInvoiceSignCommand>(c => c.Id == 5 && c.RequestId == "r1"), It.IsAny<CancellationToken>()), Times.Once);
        audit.Verify(a => a.AccessDenied(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task SignIssue_ThieuQuyenSign_403MaActionDeniedKhongChayDichVuVaGhiMotDongTuChoi()
    {
        var (controller, service, audit, users, http) = Build("EInvoice/Issue");

        var result = await controller.SignIssue(new EInvoiceSignCommand { RequestId = "r1", Id = 5 }, users.Object, audit.Object, CancellationToken.None);

        result.Status.Should().BeFalse();
        result.Message.Should().NotBeNullOrWhiteSpace();
        http.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
        http.Response.Headers[PermissionErrorCodes.Header].ToString().Should().Be(PermissionErrorCodes.ActionDenied);
        service.Verify(s => s.SignIssue(It.IsAny<EInvoiceSignCommand>(), It.IsAny<CancellationToken>()), Times.Never);
        audit.Verify(a => a.AccessDenied("EInvoice/SignIssue", It.IsAny<string>()), Times.Once);
    }

    /// <summary>
    /// Hàng rào chung cho MỌI controller của PMS: action nhận thân <c>[FromBody]</c> mà trả <see cref="IActionResult"/> thì lớp mã hoá của lõi (ReturnsRawActionResult) bỏ qua giải mã ⇒ thân rỗng ⇒ 400.
    /// Chỉ action XUẤT TỆP (tên chứa «Export» — kết quả là blob, FE gửi thân thường) được miễn.
    /// </summary>
    [Fact]
    public void ChiActionXuatTepMoiDuocTraIActionResultKhiNhanThanFromBody()
    {
        var actions = typeof(EInvoiceController).Assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(m => (Controller: t.Name, Method: m)))
            .Where(x => x.Method.GetParameters().Any(p => p.GetCustomAttribute<FromBodyAttribute>() != null))
            .ToList();
        actions.Count.Should().BeGreaterThan(50, "quét phải thấy các action ghi của cả assembly, không rỗng");

        var offenders = actions
            .Where(x =>
            {
                var type = x.Method.ReturnType.IsGenericType && x.Method.ReturnType.GetGenericTypeDefinition() == typeof(Task<>) ? x.Method.ReturnType.GetGenericArguments()[0] : x.Method.ReturnType;
                return typeof(IActionResult).IsAssignableFrom(type);
            })
            .Where(x => !x.Method.Name.Contains("Export", StringComparison.Ordinal))
            .Select(x => $"{x.Controller}.{x.Method.Name}")
            .ToList();

        offenders.Should().BeEmpty("action nhận [FromBody] mà trả IActionResult (không phải xuất tệp) bị lớp mã hoá của lõi bỏ qua giải mã ⇒ thân rỗng ⇒ 400");
    }
}
