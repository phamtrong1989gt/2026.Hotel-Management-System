using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>Mốc để lõi điền tên người dùng (<c>MapUserObjectsAsync</c>) cho cột «Người tạo» của bảng giao dịch (R-08-01-12).</summary>
public sealed class FolioUserRef
{
    /// <summary>Id người dùng.</summary>
    public int UserId { get; set; }

    /// <summary>Thông tin người dùng do lõi điền.</summary>
    public MinApplicationUserDTO? UserObject { get; set; }
}
