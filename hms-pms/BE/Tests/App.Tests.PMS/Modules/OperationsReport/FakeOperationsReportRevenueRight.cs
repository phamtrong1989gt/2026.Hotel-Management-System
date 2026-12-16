using PTCore.AspNetCore;
using PTCore.Common;

namespace App.Tests.PMS.Modules.OperationsReport;

/// <summary>Giả <see cref="IAuthorizedUserResolver"/> cho kiểm quyền tiền của Dashboard (R-15-10-29): vai trò luôn có <c>OperationsReport/Index</c>, thêm <c>RevenueReport/Index</c> khi <paramref name="revenue"/> bật.</summary>
/// <param name="revenue">Vai trò giữ quyền Doanh thu.</param>
public sealed class FakeOperationsReportRevenueRight(bool revenue) : IAuthorizedUserResolver
{
    /// <inheritdoc />
    public Task<AuthorizedUserInfo?> GetUserByIdAsync(int userId) => Task.FromResult<AuthorizedUserInfo?>(null);

    /// <inheritdoc />
    public List<string>? GetRoleActionHashes(int userId, string roleCode, int departmentId)
        => revenue ? [Hash("operationsreport/index"), Hash("revenuereport/index")] : [Hash("operationsreport/index"), Hash("revenuereport/export")];

    private static string Hash(string value) => UtilityFunction.Md5Hash(value);
}
