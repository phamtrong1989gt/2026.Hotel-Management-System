using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Quyền THỨ HAI mà người gọi cũng phải có, đi kèm <see cref="AuthorizePermissionAttribute"/> (phải qua CẢ HAI). Dùng cho đường vừa làm một việc
/// vừa trả nội dung mà quyền xem riêng đang gác, ví dụ in phiếu ra tệp. Cùng bộ lọc quyền của lõi nên cùng luật từ chối và nhật ký an ninh.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class RequireAlsoPermissionAttribute : TypeFilterAttribute
{
    /// <summary>Khai quyền thứ hai.</summary>
    /// <param name="action">Mã hành động của controller hiện tại.</param>
    public RequireAlsoPermissionAttribute(string action)
        : base(typeof(PermissionFilter))
    {
        Action = action;
        Arguments = [new RoleType { Action = action }];
    }

    /// <summary>Mã hành động bắt buộc thêm.</summary>
    public string Action { get; }
}
