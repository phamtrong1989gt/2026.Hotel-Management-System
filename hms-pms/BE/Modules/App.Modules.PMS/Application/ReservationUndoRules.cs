using System.Globalization;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật THUẦN của hoàn tác MỘT phòng-đơn (ĐỢT 3, A-127): loại hoàn tác theo trạng thái, «cùng ngày hệ thống», thời hạn CF-48, khôi phục <c>StatusDateSystem</c>, mã và câu thông báo.
/// Không đọc / ghi CSDL — dịch vụ gọi dưới khoá (F-06-10, F-06-14, F-06-15).
/// </summary>
public static class ReservationUndoRules
{
    /// <summary>Tên action / quyền hoàn tác Check-in (K10, tệp luồng §3).</summary>
    public const string KindUndoCheckIn = "UndoCheckIn";

    /// <summary>Tên action / quyền hoàn tác Check-out (K11).</summary>
    public const string KindUndoCheckOut = "UndoCheckOut";

    /// <summary>Tên action / quyền hoàn tác Huỷ / NoShow (K12).</summary>
    public const string KindUndoCancel = "UndoCancel";

    /// <summary>CF-48 trống ⇒ 15 phút (R-06-10-4).</summary>
    public const int DefaultUndoMinutes = 15;

    /// <summary>R-06-10-4: quá CF-48 phút kể từ <c>StatusChangedAt</c> (hoặc mốc trống).</summary>
    public const string CodeUndoExpired = "QUA_THOI_HAN_HOAN_TAC";

    /// <summary>R-06-10-7: phòng-đơn còn giao dịch hiệu lực [AI đề xuất tên mã].</summary>
    public const string CodeActiveTransaction = "HAS_ACTIVE_TRANSACTION";

    /// <summary>R-06-14-5: phòng đã có phòng-đơn khác giữ.</summary>
    public const string CodeGateBlocked = "GATE_BLOCKED";

    /// <summary>R-06-15-5: còn phí huỷ hiệu lực.</summary>
    public const string CodeCancelFee = "CON_PHI_HUY";

    /// <summary>R-06-14-7, R-06-15-9 (LF-M06-01): kiểm tra của module khác (Folio — VW-06) không trả kết quả ⇒ vướng mức Chặn.</summary>
    public const string CodeGateUnavailable = "GATE_UNAVAILABLE";

    /// <summary>Câu GATE_UNAVAILABLE khi VW-06 của Folio không trả kết quả (R-06-14-7, R-06-15-9).</summary>
    public const string MsgFolioUnavailable = "Không kiểm tra được điều kiện của Folio";

    /// <summary>Câu GATE_UNAVAILABLE khi kiểm GATE-12 (4) của MOD-09 (hoá đơn điện tử) lỗi (R-06-14-7, R-06-15-9; A-146).</summary>
    public const string MsgInvoiceUnavailable = "Không kiểm tra được điều kiện của Hoá đơn điện tử";

    /// <summary>R-06-10-7.</summary>
    public const string MsgActiveTransaction = "Phòng còn giao dịch chưa huỷ, vui lòng huỷ trước khi hoàn tác";

    /// <summary>R-06-14-14 — nhắc, KHÔNG chặn.</summary>
    public const string MsgHourChargeReminder = "Phòng-đơn đã ghi tiền giờ. Nếu khách ở thêm, hãy huỷ giao dịch tiền giờ ở màn Folio trước khi Check-out lại, nếu không giờ rời thực bị khoá bằng giờ ra đã tính tiền.";

    /// <summary>Hoàn tác chỉ trong ngày hệ thống của lần đổi trạng thái (R-06-10-3, R-06-14-3, R-06-15-3) [AI đề xuất câu hộp].</summary>
    public const string MsgNotSameDay = "Chỉ hoàn tác được trong ngày hệ thống của lần đổi trạng thái";

    /// <summary>
    /// Hàm làm gì: loại hoàn tác áp được cho trạng thái phòng-đơn. Tham số: <paramref name="status"/>. Trả về: <see cref="KindUndoCheckIn"/> (Checkin), <see cref="KindUndoCheckOut"/> (Checkout),
    /// <see cref="KindUndoCancel"/> (Cancel / NoShow), hoặc null (Booked — không có hoàn tác). Tác dụng phụ: không.
    /// </summary>
    /// <param name="status">Trạng thái phòng-đơn.</param>
    /// <returns>Tên loại hoàn tác hoặc null.</returns>
    public static string? KindOf(EReservationRoomStatus status) => status switch
    {
        EReservationRoomStatus.Checkin => KindUndoCheckIn,
        EReservationRoomStatus.Checkout => KindUndoCheckOut,
        EReservationRoomStatus.Cancel or EReservationRoomStatus.NoShow => KindUndoCancel,
        _ => null,
    };

    /// <summary>
    /// Hàm làm gì: điều kiện (1) chung — <c>StatusDateSystem</c> bằng ngày hệ thống (R-06-10-3: theo ngày hệ thống, KHÔNG theo đồng hồ). Tham số: ngày trạng thái, ngày hệ thống. Trả về: true khi cùng ngày. Tác dụng phụ: không.
    /// </summary>
    /// <param name="statusDateSystem">Ngày hệ thống của lần đổi trạng thái gần nhất.</param>
    /// <param name="systemDate">Ngày hệ thống hiện tại.</param>
    /// <returns>Cùng ngày hay không.</returns>
    public static bool SameSystemDay(DateOnly? statusDateSystem, DateTime systemDate)
        => statusDateSystem is { } day && day == DateOnly.FromDateTime(systemDate);

    /// <summary>
    /// Hàm làm gì: CF-48 hiệu lực (R-06-10-4). Tham số: <paramref name="configured"/> — <c>Hotel.CheckInUndoWithinMinutes</c>. Trả về: số phút; trống ⇒ <see cref="DefaultUndoMinutes"/>. Tác dụng phụ: không.
    /// </summary>
    /// <param name="configured">Giá trị cấu hình (1…1.440 hoặc trống).</param>
    /// <returns>Số phút được hoàn tác.</returns>
    public static int UndoWindowMinutes(int? configured) => configured ?? DefaultUndoMinutes;

    /// <summary>
    /// Hàm làm gì: điều kiện (1b) — giờ xử lý không quá <c>StatusChangedAt</c> cộng CF-48 phút; đúng hạn vẫn được; mốc trống ⇒ quá hạn, KHÔNG dùng <c>ActualCheckInTime</c> thay (R-06-10-4, -5).
    /// Tham số: mốc, giờ hiện tại, số phút. Trả về: còn trong hạn. Tác dụng phụ: không.
    /// </summary>
    /// <param name="statusChangedAt">Lần đổi trạng thái gần nhất.</param>
    /// <param name="now">Giờ máy chủ lúc xử lý (UTC+7).</param>
    /// <param name="minutes">CF-48.</param>
    /// <returns>True khi còn trong hạn.</returns>
    public static bool WithinUndoWindow(DateTime? statusChangedAt, DateTime now, int minutes)
        => statusChangedAt is { } at && now <= at.AddMinutes(minutes);

    /// <summary>
    /// Hàm làm gì: <c>StatusDateSystem</c> sau hoàn tác Check-in (R-06-10-12): khôi phục từ <c>PrevStatusDateSystem</c>; giá trị khôi phục trống, bằng hoặc sau ngày hệ thống ⇒ trống
    /// (để GATE-06 không chặn thừa). Tham số: giá trị trước, ngày hệ thống. Trả về: giá trị mới. Tác dụng phụ: không.
    /// </summary>
    /// <param name="previous"><c>PrevStatusDateSystem</c>.</param>
    /// <param name="systemDate">Ngày hệ thống hiện tại.</param>
    /// <returns>Giá trị mới của <c>StatusDateSystem</c>.</returns>
    public static DateOnly? RestoreCheckInStatusDate(DateOnly? previous, DateTime systemDate)
        => previous is { } day && day < DateOnly.FromDateTime(systemDate) ? day : null;

    /// <summary>Câu QUA_THOI_HAN_HOAN_TAC (R-06-10-4) với [n] = CF-48.</summary>
    /// <param name="minutes">CF-48.</param>
    /// <returns>Câu thông báo.</returns>
    public static string MsgUndoExpired(int minutes) => $"Đã quá {minutes} phút kể từ lúc Check-in, không hoàn tác được";

    /// <summary>Câu GATE_BLOCKED của điều kiện (3) hoàn tác Check-out (R-06-14-5).</summary>
    /// <param name="roomCode">Mã phòng.</param>
    /// <param name="bookingReference">Mã đơn đang giữ phòng.</param>
    /// <returns>Câu thông báo.</returns>
    public static string MsgRoomHeld(string? roomCode, string? bookingReference)
        => $"Phòng {roomCode} đã có phòng-đơn khác giữ (đơn {bookingReference}), không hoàn tác Check-out được.";

    /// <summary>Câu CON_PHI_HUY (R-06-15-5 — chữ của MOD-08, Reservation đặt thay khi Folio chưa công bố GATE-12; decisions #38).</summary>
    /// <param name="amount">Tổng phí huỷ hiệu lực.</param>
    /// <returns>Câu thông báo.</returns>
    public static string MsgCancelFee(decimal amount)
        => $"Phòng-đơn còn phí huỷ {amount.ToString("#,0", CultureInfo.InvariantCulture)}; hãy huỷ giao dịch phí huỷ cùng ngày hệ thống trước bằng Huỷ giao dịch rồi hoàn tác lại; "
           + "sau khi hoàn tác thì huỷ khoản cân bill ghi cùng phí huỷ (công nợ đối tác hoặc thanh toán của phí huỷ) nếu có";

    /// <summary>Cảnh báo (không chặn) khi phòng của phòng-đơn đã bị phòng-đơn khác giữ ⇒ bỏ gán phòng để xếp lại (R-06-15-12) [AI đề xuất câu].</summary>
    /// <param name="roomCode">Mã phòng.</param>
    /// <param name="bookingReference">Mã đơn đang giữ phòng.</param>
    /// <returns>Câu cảnh báo.</returns>
    public static string MsgRoomReleased(string? roomCode, string? bookingReference)
        => $"Phòng {roomCode} đã có phòng-đơn khác giữ (đơn {bookingReference}): phòng-đơn về Đã đặt và bỏ gán phòng, hãy Xếp phòng lại.";
}
