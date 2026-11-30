using App.Modules.PMS.Domain.HotelScope;

namespace App.Modules.PMS.Persistence.HotelScope;

/// <summary>
/// Đường GHI hẹp, TƯỜNG MINH cho khách sạn MỚI — đối xứng <see cref="ICrossHotelReadRepository{T}"/> (H1b; PRD Hotel §9.4 GAP G2, R-02-01-30). Chỉ dùng TRONG giao dịch K77 «Thêm khách sạn»; ngoài đường này mọi hàm ghi vẫn chỉ ghi được khách sạn của request.
/// <see cref="HotelScopedRepository{T, TRepo}"/> CÀI giao diện này cho MỌI repository có phạm vi, nhưng chỉ giao diện repository của entity được ghi cho khách sạn mới (20 đích: <c>TaxAndServiceCharge</c>, <c>Warehouse</c>, <c>TimeSystem</c> + 17 đích của bộ chuẩn A-107) khai thêm <c>ICrossHotelWriteRepository&lt;T&gt;</c> thì mã mới gọi được.
/// Gate <c>HotelScopeArchitectureTests</c> ràng THEO CẶP người gọi ↔ đích: <c>HotelService</c> (K77) → <c>TaxAndServiceCharge</c> / <c>Warehouse</c>; <c>NightAuditHotelCreatedHandler</c> (bên nhận EV-18, chạy đồng bộ trong chính giao dịch K77) → <c>TimeSystem</c>; không tệp nào khác được nhắc <c>AddForNewHotelAsync</c>.
/// <para>Phần <c>TimeSystem</c> + người gọi thứ hai là mở rộng 2026-11-26 (MOD-11, F-11-01 R-11-01-3) — quyết định A-95 (dev chốt 2026-11-26).</para>
/// <para>Mở rộng 2026-11-29 (A-107): người gọi THỨ BA <c>HotelDefaultsHotelCreatedHandler</c> (bên nhận EV-18 nạp bộ danh mục chuẩn) → 19 đích: sáu danh mục MOD-01, kho / thuế BỔ SUNG, khu vực, tầng, loại phòng, loại dịch vụ, dịch vụ, gán dịch vụ, ca, nhóm đối tác, đối tác, mẫu và quy tắc thông báo; mỗi đích khai giao diện này ở giao diện repository và <c>override AllowNewHotelWrites</c>; gate canh theo CẶP.</para>
/// </summary>
/// <typeparam name="T">Entity theo khách sạn dạng <see cref="IHotelScoped"/> (dạng <see cref="ISharedOrHotelScoped"/> không dùng được).</typeparam>
public interface ICrossHotelWriteRepository<T> where T : class
{
    /// <summary>
    /// Hàm làm gì: thêm (INSERT) MỘT bản ghi con mang <c>HotelId</c> của khách sạn <paramref name="newHotel"/> — khách sạn VỪA được thêm trong CHÍNH giao dịch đang mở của request này. Tham số: <paramref name="newHotel"/> — entity <c>Hotel</c> vừa <c>SaveChanges</c> (đã có Id);
    /// <paramref name="entity"/> — bản ghi con (<c>HotelId</c> client / mapper đặt bị bỏ, repository đặt lại = Id khách sạn mới); <paramref name="cancellationToken"/> — token huỷ.
    /// Tác dụng phụ: đánh dấu Added trong bộ theo dõi (chưa lưu — lưu bằng <c>SaveChangesAsync</c> cùng giao dịch) và cấp giấy phép MỘT LẦN cho đúng thực thể này.
    /// <para><b>Ném:</b> <see cref="InvalidOperationException"/> khi KHÔNG có giao dịch CSDL đang mở (K77 phải là MỘT giao dịch — <c>ITransactionExecutor</c>), khi <paramref name="newHotel"/> chưa có Id (chưa lưu), khi thực thể đã được cấp phép; <see cref="HotelAccessDeniedException"/> (⇒ 403) khi
    /// <paramref name="newHotel"/> KHÔNG phải khách sạn vừa INSERT trong giao dịch hiện tại của request này (Id có từ trước, Id lạ, giao dịch khác) — repository kiểm bằng sổ do context ghi nhận chứ không tin tham số; <see cref="NotSupportedException"/> khi entity không phải <see cref="IHotelScoped"/>.</para>
    /// <para><b>KHÔNG</b> cho sửa / xoá / đọc hàng của khách sạn khác; bộ lọc đọc không đổi (bản ghi vừa ghi vẫn KHÔNG thấy được từ khách sạn của request). Điểm chặn trung tâm kiểm LẠI lúc lưu: chỉ <c>Added</c>, <c>HotelId</c> không đổi, đúng giao dịch.</para>
    /// </summary>
    /// <param name="newHotel">Khách sạn mới vừa lưu trong giao dịch này.</param>
    /// <param name="entity">Bản ghi con sẽ INSERT.</param>
    /// <param name="cancellationToken">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất khi đã đánh dấu Added.</returns>
    Task AddForNewHotelAsync(IHotelRoot newHotel, T entity, CancellationToken cancellationToken = default);
}
