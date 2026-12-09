using App.Api.PMS.Composition;
using PTCore.Tests.Architecture;

namespace App.Tests.PMS.Architecture;

/// <summary>
/// Cổng R67 của PHẦN MỀM: mọi controller của module nghiệp vụ (PMS) phải có bảng khoá mức quyền — tệp <c>Modules/{Module}/{Module}ControllersPermissionTests.cs</c>
/// gọi <c>ControllerPermissionMap.AssertMatches(typeof(XController), …)</c> (hoặc lớp test viết riêng mang <c>[PermissionMapFor(typeof(XController))]</c>).
/// Đổi mức quyền một hành động ⇒ bảng của controller đó đỏ; thêm controller không có bảng ⇒ cổng này đỏ. Hạ tầng ở lõi: <see cref="ControllerPermissionCoverage"/>.
/// Chép từ khuôn dự án mới khi nâng lõi 7.2.x (phiếu HMS-PMS-to-7.2, mục «Bản vá 7.2.x» của upgrade/7.2/README.md).
/// </summary>
public sealed class AppControllerPermissionCoverageTests
{
    /// <summary>
    /// Nợ cũ: tên lớp controller → lý do chưa có bảng. Phần mềm mới để RỖNG (luật sinh mã tạo bảng cùng lúc sinh controller).
    /// Chỉ được gỡ dòng; thêm dòng là quyết định có lý do, phải qua review. Dòng thừa (controller đã có bảng) hoặc lạ (không còn controller) cũng đỏ.
    /// </summary>
    private static readonly Dictionary<string, string> Debt = new(StringComparer.Ordinal);

    /// <summary>Hàm làm gì: mọi controller của <c>ProjectComposition.ControllerAssemblies</c> có bảng khoá mức quyền hoặc dòng nợ có lý do. Tác dụng phụ: nạp + đọc IL assembly test.</summary>
    [Fact]
    public void MoiController_CoBangKhoaMucQuyen_HoacNoCoLyDo()
        => ControllerPermissionCoverage.AssertCovered(ProjectComposition.ControllerAssemblies, typeof(AppControllerPermissionCoverageTests).Assembly, Debt);
}
