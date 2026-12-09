using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật THUẦN của lưới giá phòng-đơn × đêm (B1 GetPriceGrid) và sửa giá theo đêm (B2 PreviewRoomPrices / EditRoomPrices) — F-06-04 R-06-04-17 ĐỔI 2026-12-03 theo dev (UI-06-01-14), ui-design-detail 2.4.5.
/// Một nguồn cho lý do khoá ô (lưới và lệnh dùng CHUNG — ô giao diện thấy khoá thì lệnh cũng loại đúng lý do đó).
/// </summary>
public static class ReservationPriceGridRules
{
    /// <summary>Ô sửa được.</summary>
    public const string LockNone = "NONE";

    /// <summary>Đêm đã có tiền phòng hiệu lực (VW-06) — sửa ở Folio bằng huỷ / điều chỉnh.</summary>
    public const string LockPosted = "POSTED";

    /// <summary>Đêm trước ngày hệ thống.</summary>
    public const string LockPast = "PAST";

    /// <summary>Phòng-đơn nhóm cuối (Checkout / Cancel / NoShow).</summary>
    public const string LockFinal = "FINAL";

    /// <summary>Phòng-đơn thuê giờ — giá tính khi Check-out (BR-M06-050: không có dòng giá).</summary>
    public const string LockHourly = "HOURLY";

    /// <summary>Lệnh gửi đêm không có dòng giá hiệu lực của phòng-đơn (ngoài thời gian ở / đêm đã cắt).</summary>
    public const string LockNotInStay = "NOT_IN_STAY";

    /// <summary>Mã từ chối khi Lưu mà có đêm bị loại (đổi trạng thái giữa chừng) — KHÔNG ghi gì, trả danh sách mới.</summary>
    public const string CodeNightLocked = "NIGHT_LOCKED";

    /// <summary>Mã từ chối khi lệnh không đổi gì.</summary>
    public const string CodeNoChange = "NO_CHANGE";

    /// <summary>Mã từ chối giá ngoài khoảng / không nguyên đồng.</summary>
    public const string CodePriceInvalid = "PRICE_INVALID";

    /// <summary>Mã từ chối đầu vào sai hình (rỗng, trùng đêm, phòng-đơn không thuộc đơn, vượt trần).</summary>
    public const string CodeInputInvalid = "INPUT_INVALID";

    /// <summary>Nguồn giá mới: nhập tay.</summary>
    public const string SourceManual = "MANUAL";

    /// <summary>Nguồn giá mới: tra lại bảng giá (VW-08).</summary>
    public const string SourceRate = "RATE";

    /// <summary>Số phòng-đơn tối đa của một lệnh (= trần CF-10 mặc định của đơn) [AI-PROPOSED decisions #87].</summary>
    public const int MaxRooms = 500;

    /// <summary>Số đêm tối đa của một lệnh (100 dòng / trang × ~31 đêm, dư cho đơn dài) [AI-PROPOSED decisions #87].</summary>
    public const int MaxCells = 5000;

    /// <summary>Giá tối đa (DC-11).</summary>
    public const decimal MaxPrice = 9_999_999_999_999m;

    /// <summary>Câu khi Lưu gặp đêm đã đổi trạng thái giữa chừng.</summary>
    public const string MsgNightLocked = "Có đêm vừa đổi trạng thái (đã ghi tiền phòng / sang ngày mới / phòng đã trả) nên không sửa được nữa. Xem lại danh sách đêm bị loại rồi lưu lại.";

    /// <summary>Câu khi lệnh không đổi gì.</summary>
    public const string MsgNoChange = "Không có đêm nào đổi giá";

    /// <summary>Câu khi giá sai.</summary>
    public const string MsgPriceInvalid = "Giá phải là số nguyên đồng từ 0 đến 9.999.999.999.999";

    /// <summary>Câu khi danh sách rỗng.</summary>
    public const string MsgEmpty = "Chưa chọn đêm nào để đổi giá";

    /// <summary>Câu khi trùng đêm.</summary>
    public const string MsgDuplicateNight = "Một đêm của một phòng-đơn chỉ được gửi một lần";

    /// <summary>Câu khi phòng-đơn không thuộc đơn.</summary>
    public const string MsgRoomNotInReservation = "Phòng-đơn không thuộc đơn này";

    /// <summary>Câu khi vượt trần.</summary>
    public const string MsgTooMany = "Mỗi lần lưu tối đa 500 phòng-đơn và 5000 đêm";

    /// <summary>
    /// Hàm làm gì: lý do khoá của MỘT ô theo thứ tự kiểm của thiết kế (2.4.5 mục 3): đã ghi tiền phòng → trước ngày hệ thống → phòng-đơn nhóm cuối → thuê giờ → sửa được.
    /// Tham số: trạng thái / hình thức thuê của phòng-đơn, ngày của đêm, ngày hệ thống (null ⇒ coi như mọi đêm đã qua — fail-closed), cờ đã ghi tiền phòng. Trả về: mã lý do. Tác dụng phụ: không.
    /// </summary>
    /// <param name="status">Trạng thái phòng-đơn.</param>
    /// <param name="rental">Hình thức thuê.</param>
    /// <param name="night">Ngày của đêm.</param>
    /// <param name="systemDate">Ngày hệ thống.</param>
    /// <param name="posted">Đêm đã có tiền phòng hiệu lực.</param>
    /// <returns>Mã lý do khoá.</returns>
    public static string CellLock(EReservationRoomStatus status, ERentalType rental, DateTime night, DateTime? systemDate, bool posted)
    {
        if (posted)
            return LockPosted;
        if (systemDate is not { } today || night.Date < today.Date)
            return LockPast;
        if (!IsOpen(status))
            return LockFinal;
        return rental == ERentalType.Hour ? LockHourly : LockNone;
    }

    /// <summary>Hàm làm gì: lý do khoá CẢ dòng (nhóm cuối trước thuê giờ). Trả về: <see cref="LockFinal"/> · <see cref="LockHourly"/> · <see cref="LockNone"/>. Tác dụng phụ: không.</summary>
    /// <param name="status">Trạng thái phòng-đơn.</param>
    /// <param name="rental">Hình thức thuê.</param>
    /// <returns>Mã lý do khoá dòng.</returns>
    public static string RowLock(EReservationRoomStatus status, ERentalType rental)
        => !IsOpen(status) ? LockFinal : rental == ERentalType.Hour ? LockHourly : LockNone;

    /// <summary>Phòng-đơn còn mở (Booked / Checkin).</summary>
    /// <param name="status">Trạng thái phòng-đơn.</param>
    /// <returns>true khi Booked hoặc Checkin.</returns>
    public static bool IsOpen(EReservationRoomStatus status) => status is EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin;

    /// <summary>Giá hợp lệ: nguyên đồng 0..<see cref="MaxPrice"/> (DC-11).</summary>
    /// <param name="price">Giá.</param>
    /// <returns>true khi hợp lệ.</returns>
    public static bool PriceValid(decimal price) => price >= 0 && price <= MaxPrice && price == decimal.Truncate(price);

    /// <summary>
    /// Hàm làm gì: câu đọc được cho đêm bị loại (tooltip ô khoá + hộp Lưu giá). Tham số: mã lý do, ngày của đêm, ngày hệ thống. Trả về: câu tiếng Việt. Tác dụng phụ: không.
    /// </summary>
    /// <param name="reason">Mã lý do.</param>
    /// <param name="night">Ngày của đêm.</param>
    /// <param name="systemDate">Ngày hệ thống.</param>
    /// <returns>Câu.</returns>
    public static string LockMessage(string reason, DateTime night, DateTime? systemDate) => reason switch
    {
        // Dev chốt 2026-12-04: câu nói CÁCH xử lý — đã ghi tiền phòng ⇒ huỷ giao dịch ở Folio trước khi sửa; ngày đã qua ⇒ không sửa được.
        LockPosted => $"Đêm {ReservationRules.ShowDate(night)} đã có giao dịch tiền phòng — huỷ giao dịch tiền phòng ở Folio trước khi sửa giá",
        LockPast => systemDate is { } today ? $"Đêm {ReservationRules.ShowDate(night)}: ngày đã qua (trước ngày hệ thống {ReservationRules.ShowDate(today)}) — không sửa được" : $"Đêm {ReservationRules.ShowDate(night)}: khách sạn chưa có ngày hệ thống",
        LockFinal => $"Đêm {ReservationRules.ShowDate(night)}: phòng-đơn đã ở trạng thái cuối — không sửa giá",
        LockHourly => $"Đêm {ReservationRules.ShowDate(night)}: thuê giờ — giá tính khi Check-out",
        LockNotInStay => $"Đêm {ReservationRules.ShowDate(night)} không nằm trong thời gian ở của phòng-đơn",
        _ => $"Đêm {ReservationRules.ShowDate(night)}",
    };

    /// <summary>
    /// Hàm làm gì: dãy đêm LIÊN TIẾP từ đêm nhỏ nhất tới lớn nhất (cột của lưới). Tham số: các ngày. Trả về: danh sách tăng dần (rỗng khi không có ngày). Tác dụng phụ: không.
    /// </summary>
    /// <param name="dates">Các ngày có ô.</param>
    /// <returns>Dãy đêm liên tiếp.</returns>
    public static List<DateTime> NightRange(IEnumerable<DateTime> dates)
    {
        var list = dates.Select(x => x.Date).ToList();
        if (list.Count == 0)
            return [];
        var result = new List<DateTime>();
        for (var night = list.Min(); night <= list.Max(); night = night.AddDays(1))
            result.Add(night);
        return result;
    }
}
