using System.Linq.Expressions;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Moq;
using PTCore.Application;
using PTCore.Modules.Identity.Domain;
using PTCore.Modules.Identity.Persistence;

namespace App.Tests.PMS.HotelScope;

/// <summary>Dựng <see cref="CrossHotelAccess"/> THẬT cho test: người dùng có vai trò ở đúng các đơn vị khai (chỉ bảng vai trò của lõi là giả).</summary>
internal static class RoleBasedCrossHotelAccess
{
    /// <summary>Hàm làm gì: dựng bộ quyền xem chéo. Tham số: ngữ cảnh khách sạn, người dùng, repository khách sạn, <paramref name="departments"/> — đơn vị mà người dùng có vai trò. Trả về: bộ quyền. Tác dụng phụ: không.</summary>
    public static ICrossHotelAccess Create(IHotelContext hotel, ICurrentUserService user, IHotelRepository hotels, IEnumerable<int> departments)
    {
        // Thêm một dòng của NGƯỜI KHÁC ở mọi đơn vị: quên lọc theo người dùng thì test đỏ.
        var rows = departments.Select(d => new UserRoleDepartment { UserId = user.UserId, RoleId = 1, DepartmentId = d })
            .Concat(new[] { 11, 22, 33 }.Select(d => new UserRoleDepartment { UserId = user.UserId + 1, RoleId = 1, DepartmentId = d })).ToList();
        var roles = new Mock<IUserRoleDepartmentRepository>();
        roles.Setup(x => x.GetAllAsync(It.IsAny<Expression<Func<UserRoleDepartment, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .ReturnsAsync((Expression<Func<UserRoleDepartment, bool>> p, CancellationToken _, bool _) => rows.Where(p.Compile()).ToList());
        return new CrossHotelAccess(hotel, user, roles.Object, hotels);
    }
}
