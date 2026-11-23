namespace App.Modules.PMS.Domain.HotelScope;

/// <summary>
/// Repository / DbContext CÓ PHẠM VI khách sạn bị gọi khi ngữ cảnh khách sạn RỖNG (request không mang đơn vị, tài khoản không giữ vai trò ở đơn vị đó, hoặc đơn vị hiện tại chưa được gán khách sạn, hoặc bộ tra khách sạn lỗi) — chặn theo
/// nguyên tắc fail-closed (A-82 mục 4, A-83, A-84). <c>HotelScopeViolationFilter</c> đổi nó thành HTTP 400 với thông điệp «Đơn vị hiện tại chưa được gán khách sạn».
/// </summary>
public sealed class HotelContextRequiredException : Exception
{
    /// <summary>Thông điệp chuẩn hiển thị cho người dùng.</summary>
    public const string UserMessage = "Đơn vị hiện tại chưa được gán khách sạn";

    /// <summary>Tạo ngoại lệ với thông điệp chuẩn <see cref="UserMessage"/>.</summary>
    public HotelContextRequiredException() : base(UserMessage)
    {
    }

    /// <summary>Tạo ngoại lệ với thông điệp chi tiết cho nhật ký (không chứa dữ liệu cá nhân / bí mật).</summary>
    /// <param name="message">Lý do chi tiết.</param>
    public HotelContextRequiredException(string message) : base(message)
    {
    }

    /// <summary>Tạo ngoại lệ bọc lỗi gốc (vd bộ tra khách sạn ném lỗi) — thông điệp chi tiết cho nhật ký, lỗi gốc giữ ở <see cref="Exception.InnerException"/>.</summary>
    /// <param name="message">Lý do chi tiết.</param>
    /// <param name="innerException">Lỗi gốc.</param>
    public HotelContextRequiredException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
