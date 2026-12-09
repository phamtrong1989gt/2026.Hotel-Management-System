using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>Bì nhỏ để nhờ <c>IUserMappingService</c> (quy ước <c>UserId</c> → <c>UserObject</c>) dịch mã người dùng sang tên ở nhật ký đóng ngày và bảng Vướng (R-11-04-6, R-11-02-27).</summary>
public sealed class NightAuditUserRef
{
    /// <summary>Mã người dùng của lõi.</summary>
    public int UserId { get; set; }

    /// <summary>Người dùng theo lõi (do bộ ánh xạ điền).</summary>
    public MinApplicationUserDTO? UserObject { get; set; }
}
