using PTCore.Common;
using PTCore.AspNetCore;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// Giả <see cref="IAuthorizedUserResolver"/> (hàm kiểm vai trò mà <c>PermissionFilter</c> dùng): mặc định tài khoản GIỮ mọi vai trò ở mọi đơn vị; <see cref="OnlyHolds"/> thu hẹp về danh sách (tài khoản, vai trò, đơn vị) cụ thể —
/// còn lại <see cref="GetRoleActionHashes"/> trả <c>null</c> như lõi khi tài khoản KHÔNG giữ vai trò đó. Đếm số lần gọi.
/// </summary>
public sealed class FakeAuthorizedUserResolver : IAuthorizedUserResolver
{
    private HashSet<(int UserId, string RoleCode, int DepartmentId)>? _held;
    private int _calls;

    /// <summary>Số lần <see cref="GetRoleActionHashes"/> đã được gọi.</summary>
    public int Calls => Volatile.Read(ref _calls);

    /// <summary>Móc chạy trước khi trả kết quả (để thử lỗi).</summary>
    public Action? Hook { get; set; }

    /// <summary>Hành động «controller/action» của vai trò đang giữ; mặc định không có.</summary>
    public List<string> Actions { get; } = [];

    /// <summary>Thu hẹp: chỉ các bộ (tài khoản, vai trò, đơn vị) này là «giữ vai trò».</summary>
    /// <param name="held">Các vai trò đang giữ.</param>
    public void OnlyHolds(params (int UserId, string RoleCode, int DepartmentId)[] held) => _held = held.ToHashSet();

    /// <inheritdoc />
    public Task<AuthorizedUserInfo?> GetUserByIdAsync(int userId) => Task.FromResult<AuthorizedUserInfo?>(null);

    /// <inheritdoc />
    public List<string>? GetRoleActionHashes(int userId, string roleCode, int departmentId)
    {
        Interlocked.Increment(ref _calls);
        Hook?.Invoke();
        return _held is null || _held.Contains((userId, roleCode, departmentId)) ? Actions.Select(x => UtilityFunction.Md5Hash(x.ToLower())).ToList() : null;
    }
}
