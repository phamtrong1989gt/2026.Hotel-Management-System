using PTCore.Application;

namespace App.Tests.PMS.HotelScope;

/// <summary>Giả <see cref="ICurrentUserService"/>: <c>DepartmentId</c> đặt tay (đại diện số cuối của header <c>RoleCode</c>); <c>RoleCode</c> mặc định «admin» khi có đơn vị (như header «admin-{đơn vị}»).</summary>
public sealed class FakeCurrentUserService : ICurrentUserService
{
    private string? _roleCode;

    /// <summary>Tạo bản giả với đơn vị cho trước (0 = request không mang đơn vị).</summary>
    /// <param name="departmentId">Đơn vị đang chọn.</param>
    public FakeCurrentUserService(int departmentId) => DepartmentId = departmentId;

    /// <inheritdoc />
    public int UserId { get; set; } = 1;

    /// <inheritdoc />
    public string? RoleCode
    {
        get => _roleCode ?? (DepartmentId > 0 ? "admin" : null);
        set => _roleCode = value;
    }

    /// <inheritdoc />
    public int DepartmentId { get; set; }
}
