using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace App.Tests.PMS.HotelScope;

/// <summary><see cref="IHttpContextAccessor"/> có giá trị cố định, không phụ thuộc AsyncLocal (như bộ giả của lõi) — test đặt <see cref="HttpContext"/> trước mỗi «request».</summary>
public sealed class FixedHttpContextAccessor : IHttpContextAccessor
{
    /// <inheritdoc />
    public HttpContext? HttpContext { get; set; }

    /// <summary>
    /// Hàm làm gì: dựng request giả mang header <c>RoleCode</c> + claim <c>sid</c> (tài khoản) — đúng hai nguồn mà <c>CurrentUserService</c> của lõi đọc. Tham số: <paramref name="roleCodeHeader"/> — giá trị header (null = không gửi);
    /// <paramref name="userId"/> — tài khoản (0 = chưa đăng nhập); <paramref name="requestServices"/> — scope DI của request (cho nơi lấy <c>IHotelContext</c> qua <c>HttpContext.RequestServices</c>).
    /// </summary>
    /// <param name="roleCodeHeader">Giá trị header RoleCode.</param>
    /// <param name="userId">Id tài khoản.</param>
    /// <param name="requestServices">Provider của scope request.</param>
    /// <returns>HttpContext giả.</returns>
    public static HttpContext Request(string? roleCodeHeader, int userId = 7, IServiceProvider? requestServices = null)
    {
        var http = new DefaultHttpContext();
        if (roleCodeHeader is not null) http.Request.Headers["RoleCode"] = roleCodeHeader;
        if (userId > 0) http.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sid", userId.ToString())], "Test"));
        if (requestServices is not null) http.RequestServices = requestServices;
        return http;
    }
}
