using PTCore.AspNetCore;
using PTCore.Common;

namespace App.Tests.PMS.Modules.Complaint;

/// <summary>Giả <see cref="IAuthorizedUserResolver"/> cho kiểm quyền cột «Nội dung»: vai trò luôn có <c>Complaint/Index</c>, thêm <c>Complaint/Detail</c> khi <paramref name="detail"/> bật.</summary>
/// <param name="detail">Vai trò có quyền xem chi tiết khiếu nại.</param>
public sealed class FakeComplaintDetailRight(bool detail) : IAuthorizedUserResolver
{
    /// <inheritdoc />
    public Task<AuthorizedUserInfo?> GetUserByIdAsync(int userId) => Task.FromResult<AuthorizedUserInfo?>(null);

    /// <inheritdoc />
    public List<string>? GetRoleActionHashes(int userId, string roleCode, int departmentId)
        => detail ? [Hash("complaint/index"), Hash("complaint/detail")] : [Hash("complaint/index")];

    private static string Hash(string value) => UtilityFunction.Md5Hash(value);
}
