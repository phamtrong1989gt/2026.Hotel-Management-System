namespace App.Modules.PMS.Domain.HotelScope;

/// <summary>
/// Dấu hiệu của GỐC khách sạn — entity <c>Hotel</c> (module #7), bảng KHÔNG có cột <c>HotelId</c> và KHÔNG cài <see cref="IHotelScoped"/>: <see cref="Id"/> của nó CHÍNH LÀ <c>HotelId</c> của mọi bản ghi theo khách sạn (A-10).
/// Có nó thì <c>HotelScopedDbContext</c> ghi nhận được «khách sạn này vừa được INSERT trong giao dịch hiện tại của request» — điều kiện DUY NHẤT để <c>ICrossHotelWriteRepository&lt;T&gt;.AddForNewHotelAsync</c> (đường ghi hẹp của K77, H1b) cho thêm bản ghi con mang <c>HotelId</c> của khách sạn mới.
/// <para><b>Chỉ entity <c>Hotel</c> được cài giao diện này</b> (gate <c>HotelScopeArchitectureTests</c> canh: ≤ 1 kiểu, tên <c>Hotel</c>) — cài cho kiểu khác là tự đúc «giấy phép ghi chéo khách sạn».
/// Khoá <c>Id</c> PHẢI do CSDL cấp (<c>ValueGeneratedOnAdd</c> / IDENTITY; gate canh trên mô hình EF) và lệnh Thêm khách sạn KHÔNG nhận Id: <c>HotelScopedDbContext</c> chỉ ghi nhận khách sạn có Id TẠM trước khi lưu — Id gán sẵn không bao giờ cấp phép được.</para>
/// </summary>
public interface IHotelRoot
{
    /// <summary>Khoá chính của khách sạn = <c>HotelId</c> của bản ghi con (CSDL cấp khi lưu — chỉ &gt; 0 sau <c>SaveChanges</c> thành công).</summary>
    int Id { get; }
}
