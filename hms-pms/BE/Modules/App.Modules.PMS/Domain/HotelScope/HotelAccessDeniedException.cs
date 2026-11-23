namespace App.Modules.PMS.Domain.HotelScope;

/// <summary>
/// Yêu cầu chạm bản ghi của khách sạn KHÁC khách sạn của đơn vị hiện tại (đọc theo Id, sửa, xoá, ghi vào mẫu chung…) — phải bị TỪ CHỐI ở backend (SRS §5.2 / D13, test M15 số 4; A-82 mục 4).
/// <c>HotelScopeViolationFilter</c> đổi nó thành HTTP 403. Thông điệp dành cho nhật ký bảo mật, KHÔNG gửi nguyên văn cho client.
/// </summary>
public sealed class HotelAccessDeniedException : Exception
{
    /// <summary>Tạo ngoại lệ với thông điệp cho nhật ký (không chứa dữ liệu cá nhân / bí mật).</summary>
    /// <param name="message">Lý do từ chối.</param>
    public HotelAccessDeniedException(string message) : base(message)
    {
    }
}
