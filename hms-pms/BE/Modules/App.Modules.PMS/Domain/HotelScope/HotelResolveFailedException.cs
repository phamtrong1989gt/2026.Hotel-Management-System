namespace App.Modules.PMS.Domain.HotelScope;

/// <summary>
/// Việc xác định khách sạn của đơn vị hiện tại BỊ LỖI HẠ TẦNG (bộ kiểm vai trò / <see cref="IHotelResolver"/> ném lỗi: mất kết nối CSDL, hết thời gian chờ…) — KHÁC với «đơn vị chưa được gán khách sạn» (<see cref="HotelContextRequiredException"/>, lỗi cấu hình).
/// Vẫn fail-closed và vẫn HTTP 400 (A-84 mục E) nhưng mang mã riêng <c>HOTEL_RESOLVE_FAILED</c> và thông điệp «thử lại sau» để người dùng / FE / vận hành không nhầm với cấu hình thiếu. Lỗi gốc giữ ở <see cref="Exception.InnerException"/> và được GHI NHẬT KÝ.
/// </summary>
public sealed class HotelResolveFailedException : Exception
{
    /// <summary>Thông điệp chuẩn hiển thị cho người dùng.</summary>
    public const string UserMessage = "Không xác định được khách sạn của đơn vị hiện tại, thử lại sau";

    /// <summary>Tạo ngoại lệ bọc lỗi gốc; thông điệp chi tiết cho nhật ký (không chứa dữ liệu cá nhân / bí mật).</summary>
    /// <param name="message">Lý do chi tiết.</param>
    /// <param name="innerException">Lỗi gốc của bộ kiểm vai trò / bộ tra khách sạn.</param>
    public HotelResolveFailedException(string message, Exception? innerException) : base(message, innerException)
    {
    }
}
