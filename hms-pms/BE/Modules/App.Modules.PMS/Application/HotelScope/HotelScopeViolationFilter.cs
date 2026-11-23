using App.Modules.PMS.Domain.HotelScope;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;
using PTCore.AspNetCore;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.HotelScope;

/// <summary>
/// Bộ lọc action TOÀN CỤC đổi vi phạm phạm vi khách sạn thành đáp ứng HTTP đúng (A-82 mục 2 và 4): bản ghi khách sạn khác ⇒ <b>403</b> (+ <c>X-Error-Code: HOTEL_ACCESS_DENIED</c>, ghi <c>ISecurityAuditSink.AccessDenied</c>);
/// ngữ cảnh rỗng ⇒ <b>400</b> «Đơn vị hiện tại chưa được gán khách sạn» (+ <c>HOTEL_NOT_ASSIGNED</c>); LỖI HẠ TẦNG khi xác định khách sạn ⇒ <b>400</b> «Không xác định được khách sạn của đơn vị hiện tại, thử lại sau» (+ <c>HOTEL_RESOLVE_FAILED</c>, ghi nhật ký Error kèm lỗi gốc, KHÔNG ghi sự kiện bảo mật). Bộ lọc KHÔNG đọc header nào và KHÔNG tự tìm khách sạn — khách sạn do <see cref="IHotelContext"/> tra từ <c>DepartmentId</c> của <c>RoleCode</c> (A-83); bộ lọc chỉ GỌI SẴN <see cref="IHotelContext.PrefetchAsync"/> ở đầu action (bất đồng bộ, trước khi EF cần — A-84 vòng ba mục 4).
/// <para>Vì sao cần: <c>GlobalExceptionHandler</c> của lõi chỉ ánh xạ <c>AuthenticationRequiredException</c> → 401, còn mọi ngoại lệ khác → 200 + <c>ServerError</c>; và dịch vụ sinh ra bắt <c>catch (Exception)</c> + <c>LogErrorAndReturn</c> (200 + Status=false) nên ngoại lệ không tới được bộ xử lý toàn cục.
/// Repository ghi vi phạm vào <see cref="IHotelContext.Violation"/> trước khi ném; bộ lọc đọc nó SAU action (và cả <c>ExceptionContext</c> nếu ngoại lệ lọt ra) rồi THAY kết quả — không nuốt lặng lẽ: có nhật ký bảo mật + cảnh báo.</para>
/// </summary>
public sealed class HotelScopeViolationFilter : IAsyncActionFilter
{
    private readonly IHotelContext _hotelContext;
    private readonly ISecurityAuditSink _audit;
    private readonly ILogger<HotelScopeViolationFilter> _logger;

    /// <summary>Tạo bộ lọc (DI cấp theo request).</summary>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    /// <param name="audit">Nhật ký sự kiện bảo mật của lõi.</param>
    /// <param name="logger">Nhật ký ứng dụng.</param>
    public HotelScopeViolationFilter(IHotelContext hotelContext, ISecurityAuditSink audit, ILogger<HotelScopeViolationFilter> logger)
    {
        _hotelContext = hotelContext;
        _audit = audit;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        // A-84 vòng ba mục 4: phân giải khách sạn BẤT ĐỒNG BỘ ngay ở đầu action, TRƯỚC khi EF / repository cần — để mọi truy vấn và hàm đồng bộ về sau chỉ ĐỌC giá trị đã nhớ (bộ tra thật có thể đọc bảng Hotel bằng chính
        // OperationalContext; chạy nó giữa lúc EF lấy tham số ⇒ «second operation» / treo). Lỗi hạ tầng không làm hỏng action không dùng dữ liệu có phạm vi (xem IHotelContext.PrefetchAsync).
        await _hotelContext.PrefetchAsync(context.HttpContext.RequestAborted);

        var executed = await next();
        var violation = _hotelContext.Violation
            ?? (executed.Exception is HotelAccessDeniedException or HotelContextRequiredException or HotelResolveFailedException ? executed.Exception : null);
        if (violation is null) return;

        var resource = $"{executed.RouteData.Values["controller"]}/{executed.RouteData.Values["action"]}";
        if (executed.Exception is { } other && !ReferenceEquals(other, violation))
            _logger.LogWarning(other, "Ngoại lệ đi kèm vi phạm phạm vi khách sạn tại {Resource} — kết quả bị thay bằng đáp ứng chặn.", resource);

        executed.Exception = null;
        executed.ExceptionHandled = true;
        if (violation is HotelResolveFailedException)
        {
            // Lỗi HẠ TẦNG, không phải quyết định bảo mật ⇒ KHÔNG ghi sự kiện bảo mật; ghi Error kèm lỗi gốc (InnerException nằm trong ngoại lệ) để vận hành thấy nguyên nhân thật.
            _logger.LogError(violation, "Phân giải khách sạn lỗi hạ tầng tại {Resource} — trả 400 {Code}.", resource, HotelScopeErrorCodes.ResolveFailed);
            executed.HttpContext.Response.Headers[PermissionErrorCodes.Header] = HotelScopeErrorCodes.ResolveFailed;
            executed.Result = new ObjectResult(new APIResponse<object>
            {
                Status = false,
                ErrorCode = ResponseCode.InvalidData,
                Message = HotelResolveFailedException.UserMessage,
            })
            { StatusCode = StatusCodes.Status400BadRequest };
            return;
        }

        if (violation is HotelContextRequiredException)
        {
            _audit.SecurityBlocked(resource, violation.Message);
            executed.HttpContext.Response.Headers[PermissionErrorCodes.Header] = HotelScopeErrorCodes.NotAssigned;
            executed.Result = new ObjectResult(new APIResponse<object>
            {
                Status = false,
                ErrorCode = ResponseCode.InvalidData,
                Message = HotelContextRequiredException.UserMessage,
            })
            { StatusCode = StatusCodes.Status400BadRequest };
            return;
        }

        _audit.AccessDenied(resource, violation.Message);
        executed.HttpContext.Response.Headers[PermissionErrorCodes.Header] = HotelScopeErrorCodes.AccessDenied;
        executed.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
    }
}
