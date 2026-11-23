namespace App.Modules.PMS.Domain.HotelScope;

/// <summary>
/// Khoá ngoại tham chiếu tới bản ghi KHÔNG TỒN TẠI (<c>RequireSameHotelAsync</c>, A-84 mục 4) — khác với bản ghi tồn tại ở khách sạn KHÁC (<see cref="HotelAccessDeniedException"/> ⇒ 403). Là <see cref="ArgumentException"/> nên
/// <c>GlobalExceptionHandler</c> của lõi, nếu để lọt, đổi thành 200 + <c>InvalidData</c> («Dữ liệu đầu vào không hợp lệ»); dịch vụ nên bắt riêng và trả lỗi «không tìm thấy» theo nghiệp vụ của nó.
/// </summary>
public sealed class HotelReferenceNotFoundException : ArgumentException
{
    /// <summary>Tạo ngoại lệ cho tham chiếu không tồn tại.</summary>
    /// <param name="entityName">Tên entity được tham chiếu.</param>
    /// <param name="id">Id tham chiếu.</param>
    public HotelReferenceNotFoundException(string entityName, int id) : base($"{entityName} #{id} không tồn tại (khoá ngoại tham chiếu tới bản ghi không có).")
    {
        EntityName = entityName;
        ReferencedId = id;
    }

    /// <summary>Tên entity được tham chiếu.</summary>
    public string EntityName { get; }

    /// <summary>Id tham chiếu không tồn tại.</summary>
    public int ReferencedId { get; }
}
