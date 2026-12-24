using System.Reflection;
using App.Modules.PMS.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PTCore.Application;
using PTCore.AspNetCore;
using PTCore.Modules.Reporting.Application;
using PTCore.Tests.Architecture;

namespace App.Tests.PMS.Modules.ReportPdf;

/// <summary>Cửa chuyển tiếp của viewer: phải đăng nhập, chủ lấy từ người đăng nhập, chỉ mở đường DXXRDV.</summary>
[PermissionMapFor(typeof(ReportViewerController))]   // bảng quyền của cửa này: CHỈ cần đăng nhập — khoá ở Cua_PhaiDangNhap_…
public sealed class ReportViewerControllerTests
{
    [Fact]
    public async Task ChuyenTiep_ChuLaNguoiDangNhap_KhongLayTuYeuCau()
    {
        var viewer = new Mock<IReportViewer>(MockBehavior.Strict);
        var user = new Mock<ICurrentUserService>();
        user.SetupGet(x => x.UserId).Returns(42);
        var context = new DefaultHttpContext();
        context.Request.QueryString = new QueryString("?owner=7");
        context.Request.Headers["X-Report-Owner"] = "7";
        viewer.Setup(x => x.ForwardAsync(context, "42", It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var controller = new ReportViewerController(viewer.Object, user.Object) { ControllerContext = new ControllerContext { HttpContext = context } };

        var result = controller.Forward();
        await result.ExecuteResultAsync(controller.ControllerContext);

        viewer.VerifyAll();
    }

    /// <summary>
    /// Lỗi 2026-12-21: action ghi thân phản hồi ngay (rồi trả <c>EmptyResult</c>) nên bộ lọc kết quả toàn cục <c>SyncVersionHeadersFilter</c>
    /// đặt header khi phản hồi đã bắt đầu ⇒ «Headers are read-only», HTTP/2 bị cắt, viewer không mở được báo cáo. Thân chỉ được ghi ở bước thực thi kết quả.
    /// </summary>
    [Fact]
    public async Task ChuyenTiep_ChiGhiThanKhiThucThiKetQua_KhongGhiTrongAction()
    {
        var viewer = new Mock<IReportViewer>(MockBehavior.Strict);
        var user = new Mock<ICurrentUserService>();
        user.SetupGet(x => x.UserId).Returns(42);
        var context = new DefaultHttpContext();
        var forwarded = 0;
        viewer.Setup(x => x.ForwardAsync(context, "42", It.IsAny<CancellationToken>())).Returns(Task.CompletedTask).Callback(() => forwarded++);
        var controller = new ReportViewerController(viewer.Object, user.Object) { ControllerContext = new ControllerContext { HttpContext = context } };

        var result = controller.Forward();

        forwarded.Should().Be(0, "action chưa được ghi thân: bộ lọc kết quả còn phải đặt header trước khi phản hồi bắt đầu");
        result.Should().NotBeOfType<EmptyResult>("EmptyResult sau khi action đã ghi thân là đúng cấu hình gây lỗi «Headers are read-only»");

        await result.ExecuteResultAsync(controller.ControllerContext);

        forwarded.Should().Be(1);
    }

    [Fact]
    public void Cua_PhaiDangNhap_KhongAnDanh_ChiMoDxxrdv()
    {
        var type = typeof(ReportViewerController);

        type.GetCustomAttribute<AuthorizeActiveUserAttribute>().Should().NotBeNull("tài khoản bị khoá không được đọc tiếp phiên đã mở");
        type.GetCustomAttribute<AllowAnonymousAttribute>().Should().BeNull();
        type.GetCustomAttribute<DisableApiEncryptionAttribute>().Should().NotBeNull();
        type.GetCustomAttribute<RouteAttribute>()!.Template.Should().Be("api/report-viewer");
        var actions = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        actions.Should().ContainSingle();
        actions[0].GetCustomAttribute<AllowAnonymousAttribute>().Should().BeNull();
        actions[0].GetCustomAttributes<Microsoft.AspNetCore.Mvc.Routing.HttpMethodAttribute>().Select(x => x.Template).Should().OnlyContain(x => x == "DXXRDV");
    }
}
