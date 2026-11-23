namespace App.Modules.PMS.Domain.HotelScope;

/// <summary>
/// «Giấy phép» MỘT LẦN cho MỘT thực thể cụ thể (so theo THAM CHIẾU) được INSERT với <c>HotelId</c> của khách sạn MỚI (H1b — đường ghi hẹp của K77). Gắn với đúng giao dịch CSDL đang mở lúc cấp
/// (<see cref="TransactionId"/>) — giao dịch khác, hoặc không còn giao dịch, thì giấy phép vô hiệu. Chỉ <see cref="NewHotelWriteLedger"/> tạo / đọc.
/// </summary>
/// <param name="HotelId">Khách sạn MỚI (đã INSERT trong chính giao dịch này).</param>
/// <param name="TransactionId">Giao dịch EF (<c>Database.CurrentTransaction.TransactionId</c>) lúc cấp phép.</param>
internal readonly record struct NewHotelGrant(int HotelId, Guid TransactionId);
