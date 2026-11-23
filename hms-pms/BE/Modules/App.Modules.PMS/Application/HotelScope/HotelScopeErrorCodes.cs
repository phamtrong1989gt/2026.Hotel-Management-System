namespace App.Modules.PMS.Application.HotelScope;

/// <summary>
/// Mã lỗi ở header <c>X-Error-Code</c> (cùng cơ chế <c>PermissionErrorCodes</c> của lõi — CORS đã cho lộ header này) để FE phân nhánh khi bị chặn theo khách sạn. <c>ErrorCode</c> của <c>APIResponse</c> là enum ĐÓNG
/// nên không thêm giá trị mới ở đó. FE của dự án PHẢI xử lý cả ba mã (xem README module, mục «Việc FE khi có module có phạm vi đầu tiên»).
/// </summary>
public static class HotelScopeErrorCodes
{
    /// <summary>403 — chạm bản ghi của khách sạn khác (test M15 số 4).</summary>
    public const string AccessDenied = "HOTEL_ACCESS_DENIED";

    /// <summary>400 — đơn vị hiện tại chưa được gán khách sạn (hoặc request không mang đơn vị / tài khoản không giữ vai trò ở đơn vị đó).</summary>
    public const string NotAssigned = "HOTEL_NOT_ASSIGNED";

    /// <summary>400 — LỖI HẠ TẦNG khi xác định khách sạn (bộ tra khách sạn / bộ kiểm vai trò ném lỗi); người dùng thử lại sau, vận hành xem nhật ký Error. Khác <see cref="NotAssigned"/> (lỗi cấu hình).</summary>
    public const string ResolveFailed = "HOTEL_RESOLVE_FAILED";
}
