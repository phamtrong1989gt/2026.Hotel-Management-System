using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using App.Modules.PMS.Application;
using App.Modules.PMS.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PTCore.Application;
using PTCore.AspNetCore;
using PTCore.Common;

namespace App.Tests.PMS.Modules.ShiftDefinition;

/// <summary>
/// Nhập Excel danh mục ca = THÊM ca ⇒ đòi quyền RIÊNG <c>ShiftDefinition/Create</c> (A-140, dev «chốt hết theo đề xuất»). Bảng R67 của khung buộc thuộc tính <c>[AuthorizePermission("Edit")]</c> ở
/// <c>Import</c> / <c>ImportTemplate</c> (bảng quyền ở <see cref="ShiftDefinitionControllersPermissionTests"/>) và gate cấm hai thuộc tính trên một action ⇒ quyền <c>Create</c> được kiểm THÊM trong thân
/// bằng chốt lõi <c>ExportPermissionGuard.DeniedUnlessHolds</c>. Người chỉ có Edit ⇒ 403 + ĐÚNG MỘT dòng nhật ký từ chối, bộ nhập KHÔNG được gọi; có cả Create ⇒ đi tiếp. Bỏ lời gọi chốt ⇒ ca «chỉ Edit» ĐỎ.
/// </summary>
public sealed class ShiftDefinitionImportPermissionTests
{
    private const int UserId = 7;

    private static ShiftDefinitionController NewController()
    {
        var http = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sid, UserId.ToString())], "jwt")) };
        http.Request.Headers["RoleCode"] = "qt-1";
        return new ShiftDefinitionController(new Mock<IShiftDefinitionService>().Object, new Mock<IExportService>().Object)
        {
            ControllerContext = new ControllerContext { HttpContext = http },
        };
    }

    private static IAuthorizedUserResolver Holding(params string[] actions)
    {
        var users = new Mock<IAuthorizedUserResolver>();
        users.Setup(x => x.GetRoleActionHashes(UserId, "qt", 1)).Returns(actions.Select(a => UtilityFunction.Md5Hash(("ShiftDefinition/" + a).ToLower())).ToList());
        return users.Object;
    }

    [Fact]
    public async Task ChiCoEdit_ImportVaMau_403_KhongGoiBoNhap_MotDongNhatKyMoiLan()
    {
        var import = new Mock<IImportService>(MockBehavior.Strict);   // gọi bất kỳ hàm nào ⇒ ném
        var audit = new Mock<IAuditLogger>();

        var template = NewController().ImportTemplate(new Mock<IExcelImportService>(MockBehavior.Strict).Object, import.Object, Holding("Edit"), audit.Object);
        var imported = await NewController().Import(null, dryRun: true, import.Object, Holding("Edit"), audit.Object, CancellationToken.None);

        template.Should().BeOfType<ForbidResult>();
        imported.Result.Should().BeOfType<ForbidResult>();
        audit.Verify(x => x.AccessDenied("ShiftDefinition/ImportTemplate", It.IsAny<string>()), Times.Once);
        audit.Verify(x => x.AccessDenied("ShiftDefinition/Import", It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task CoEditVaCreate_DiTiep_KhongTuChoi()
    {
        var audit = new Mock<IAuditLogger>();

        var imported = await NewController().Import(null, dryRun: true, new Mock<IImportService>().Object, Holding("Edit", "Create"), audit.Object, CancellationToken.None);

        imported.Result.Should().BeNull("đủ quyền ⇒ action trả phong bì của ImportResultHelper, không phải 403");
        imported.Value.Should().NotBeNull();
        audit.VerifyNoOtherCalls();
    }
}
