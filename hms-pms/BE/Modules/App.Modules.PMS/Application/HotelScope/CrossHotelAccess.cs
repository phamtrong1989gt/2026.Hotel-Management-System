using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using PTCore.Application;
using PTCore.Modules.Identity.Persistence;

namespace App.Modules.PMS.Application.HotelScope;

/// <summary>Cài đặt <see cref="ICrossHotelAccess"/>: đọc vai trò theo đơn vị của người dùng rồi đổi sang khách sạn.</summary>
public sealed class CrossHotelAccess : ICrossHotelAccess
{
    private readonly IHotelContext _hotelContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserRoleDepartmentRepository _userRoles;
    private readonly IHotelRepository _hotels;

    /// <summary>Hàm làm gì: khởi tạo. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="userRoles">Vai trò theo đơn vị của người dùng (lõi).</param>
    /// <param name="hotels">Repository khách sạn.</param>
    public CrossHotelAccess(IHotelContext hotelContext, ICurrentUserService currentUser, IUserRoleDepartmentRepository userRoles, IHotelRepository hotels)
    {
        _hotelContext = hotelContext;
        _currentUser = currentUser;
        _userRoles = userRoles;
        _hotels = hotels;
    }

    /// <inheritdoc />
    public async Task<HashSet<int>> ReadableHotelIdsAsync(CancellationToken ct = default)
    {
        var current = await _hotelContext.RequireHotelIdAsync(ct);
        var userId = _currentUser.UserId;
        var departments = (await _userRoles.GetAllAsync(x => x.UserId == userId, ct)).Select(x => x.DepartmentId).Distinct().ToList();
        if (departments.Count == 0)
            return [];
        return (await _hotels.GetAllAsync(x => x.Status && departments.Contains(x.DepartmentMappingId) && x.Id != current, ct)).Select(x => x.Id).ToHashSet();
    }
}
