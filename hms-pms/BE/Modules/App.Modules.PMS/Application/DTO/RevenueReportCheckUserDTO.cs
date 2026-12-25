using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một người trong cột «Số vướng theo người» của khối (g) M7: chỉ để nhờ lõi tra tên (cặp <c>UserId</c> → <c>UserObject</c>), không trả ra ngoài.</summary>
public class RevenueReportCheckUserDTO
{
    /// <summary>Mã người dùng.</summary>
    public int UserId { get; set; }

    /// <summary>Tên người dùng (lõi).</summary>
    public MinApplicationUserDTO? UserObject { get; set; }
}
