using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>Bì nhỏ để nhờ <c>IUserMappingService</c> (quy ước thuộc tính <c>UserId</c> → <c>UserObject</c>) dịch mã người dùng sang tên cho các cột người KHÁC ba cột chuẩn (người duyệt, người đóng, người nhận…).</summary>
public sealed class ShiftUserRef
{
    /// <summary>Mã người dùng của lõi.</summary>
    public int UserId { get; set; }

    /// <summary>Người dùng theo lõi (do bộ ánh xạ điền).</summary>
    public MinApplicationUserDTO? UserObject { get; set; }
}
