using PTCore.Application;
using PTCore.AspNetCore;

namespace App.Modules.PMS.Application;

/// <summary>Hỏi quyền <c>Customer/Detail</c> của đúng vai trò đang chọn — cùng câu PermissionFilter trả lời (cách PmsWorkItemProvider kiểm quyền).</summary>
public sealed class CustomerCardAccess : ICustomerCardAccess
{
    private readonly ICurrentUserService _currentUser;
    private readonly IAuthorizedUserResolver _users;

    /// <summary>Khởi tạo.</summary>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="users">Quyền theo vai trò.</param>
    public CustomerCardAccess(ICurrentUserService currentUser, IAuthorizedUserResolver users)
    {
        _currentUser = currentUser;
        _users = users;
    }

    /// <inheritdoc />
    public bool CanSearchPartialNumber()
    {
        var role = (_currentUser.RoleCode ?? string.Empty).Trim();
        var departmentId = _currentUser.DepartmentId;
        if (role.Length == 0 || departmentId <= 0)
            return false;
        var hashes = _users.GetRoleActionHashes(_currentUser.UserId, role, departmentId);
        return hashes is not null && new WorkItemContext(_currentUser.UserId, role, departmentId, hashes).Can("Customer", "Detail");
    }
}
