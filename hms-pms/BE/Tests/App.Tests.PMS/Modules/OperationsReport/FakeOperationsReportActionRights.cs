using PTCore.AspNetCore;
using PTCore.Common;

namespace App.Tests.PMS.Modules.OperationsReport;

/// <summary>Giả <see cref="IAuthorizedUserResolver"/>: vai trò giữ đúng các quyền «controller/action» (chữ thường) được khai — kiểm quyền từng nguồn của GetOverview (R-15-10-41).</summary>
/// <param name="actions">Ví dụ «roomplan/index».</param>
public sealed class FakeOperationsReportActionRights(params string[] actions) : IAuthorizedUserResolver
{
    /// <inheritdoc />
    public Task<AuthorizedUserInfo?> GetUserByIdAsync(int userId) => Task.FromResult<AuthorizedUserInfo?>(null);

    /// <inheritdoc />
    public List<string>? GetRoleActionHashes(int userId, string roleCode, int departmentId) => actions.Select(UtilityFunction.Md5Hash).ToList();
}
