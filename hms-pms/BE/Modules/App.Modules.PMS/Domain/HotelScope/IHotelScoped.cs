namespace App.Modules.PMS.Domain.HotelScope;

/// <summary>
/// Dấu hiệu của entity THEO KHÁCH SẠN, <c>HotelId</c> BẮT BUỘC (cột <c>HotelId int NOT NULL</c> — A-10, A-60). Entity có cột <c>HotelId</c> PHẢI cài giao diện này (hoặc <see cref="ISharedOrHotelScoped"/>)
/// và repository của nó PHẢI kế thừa <c>HotelScopedRepository</c> — gate <c>HotelScopeArchitectureTests</c> canh (A-82 mục 8).
/// <para>Giá trị <see cref="HotelId"/> do repository ĐẶT từ ngữ cảnh khách sạn khi thêm (giá trị client gửi bị bỏ) và bất biến sau khi tạo (SRS §5.2 / D13, BR-M03-001).</para>
/// </summary>
public interface IHotelScoped
{
    /// <summary>Khách sạn sở hữu bản ghi (A-10) — bất biến sau khi tạo.</summary>
    int HotelId { get; set; }
}
