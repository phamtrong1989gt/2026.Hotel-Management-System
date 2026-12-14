using System.Globalization;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hằng và hàm THUẦN của đợt 2 module Đặt phòng (A-113; F-06-04 sửa đơn, F-06-06 đổi phòng, F-06-07 Check-out, F-06-08 Huỷ / NoShow): mã lỗi, câu thông báo nguyên văn SRS, kiểm lý do,
/// so dấu phiên bản <c>UpdatedDate</c>, kế hoạch ngày trả khi Check-out, đêm bị cắt, bill đích mặc định của phí huỷ. Không đọc / ghi dữ liệu — test được độc lập.
/// </summary>
public static class ReservationEditRules
{
    public const int ReasonMaxLength = 500;
    public const int RoomNoteMaxLength = 1000;   // OQ-M06-018 (A-113 mục 3)
    public const int GuestMax = 100;
    public const decimal MaxFee = 9_999_999_999_999m;

    public const string CodeErrState = "ERR-STATE";
    public const string CodeReasonRequired = "REASON_REQUIRED";
    public const string CodeNotAllowed = "NOT_ALLOWED";
    public const string CodeNightHasCharge = "NIGHT_HAS_CHARGE";
    public const string CodeCheckoutBelowCutoff = "CHECKOUT_BELOW_CUTOFF";
    public const string CodePriceGroupLocked = "PRICE_GROUP_LOCKED";
    public const string CodePartnerLocked = "PARTNER_LOCKED";
    public const string CodePartnerHasReceivable = "PARTNER_HAS_RECEIVABLE";
    public const string CodeHotelMismatch = "HOTEL_MISMATCH";
    public const string CodeSameRoom = "SAME_ROOM";
    public const string CodeRoomUnavailable = "ROOM_UNAVAILABLE";
    public const string CodeReturnDatePast = "RETURN_DATE_PAST";
    public const string CodeShortenForbidden = "SHORTEN_FORBIDDEN";
    public const string CodeDepartureChanged = "DEPARTURE_CHANGED";
    public const string CodeActualTimeInvalid = "ACTUAL_TIME_INVALID";
    public const string CodeNotYetArrival = "CHUA_DEN_NGAY";
    public const string CodeOnlyCreator = "CHI_NGUOI_TAO_HUY";
    public const string CodeOnlineCodeDuplicate = "ONLINE_CODE_DUPLICATE";
    public const string CodeGuestCount = "GUEST_COUNT_INVALID";
    /// <summary>VW-22 từ chối khi đọc bill ⇒ hộp Check-out / Huỷ chặn, không coi như «không còn bill» (review #28 đợt 2).</summary>
    public const string CodeBillsUnavailable = "BILLS_UNAVAILABLE";
    /// <summary>Câu dự phòng khi Folio từ chối đọc bill mà không kèm thông điệp.</summary>
    public const string MsgBillsUnavailable = "Chưa đọc được bill của Folio. Bấm Làm mới để thử lại.";

    public const string KindDates = "DOI_NGAY";
    public const string KindAddRoom = "THEM_PHONG";
    public const string KindPriceGroup = "DOI_NHOM_NGUON_KHACH";
    public const string KindPartner = "DOI_DOI_TAC";
    public const string KindRoomType = "DOI_LOAI_PHONG";

    public const string MsgReasonRequired = "Lý do không được để trống";
    public const string MsgReasonTooLong = "Lý do tối đa 500 ký tự";
    public const string MsgNoteTooLong = "Ghi chú tối đa 1000 ký tự";
    public const string MsgGuestCount = "Số khách từ 0 đến 100";
    public const string MsgPriceGroupLocked = "Đơn đã có phòng Check-out, không đổi được nhóm đối tác";
    public const string MsgPartnerLocked = "Đơn đã có phòng Check-out, không đổi được đối tác";
    public const string MsgPartnerHasReceivable = "Đơn đã từng ghi công nợ đối tác nên không đổi được đối tác.";

    /// <summary>Đổi đối tác làm ĐỔI nhóm đối tác của đơn mà người dùng không có quyền Đổi nhóm đối tác (dev 2026-12-04 — hộp Đổi đối tác gộp, decisions #100).</summary>
    public const string MsgPriceGroupNotAllowed = "Bạn không có quyền đổi nhóm đối tác của đơn. Chọn đối tác cùng nhóm hiện tại.";
    public const string MsgShortenNotAllowed = "Bạn không có quyền rút ngắn ngày trả; ngày trả mới không được sớm hơn ngày trả hiện tại";
    public const string MsgShortenForbiddenCheckout = "Bạn không có quyền rút ngày trả khi Check-out. Sửa ngày trả bằng Sửa đơn rồi Check-out lại.";
    public const string MsgSameRoom = "Phòng mới phải khác phòng hiện tại";

    /// <summary>Đổi phòng (R-06-06-33) hoặc đổi loại phòng (R-06-04-34) qua lại giữa loại lưu trú và loại «Không lưu trú».</summary>
    public const string MsgAcrossLodging = "Không đổi được giữa phòng lưu trú và phòng không lưu trú";
    /// <summary>Q1 (điều phối chốt 2026-12-01): Cập nhật phòng-đơn chỉ đổi phòng KÈM đổi ngày; không đổi ngày ⇒ dùng Xếp phòng / Đổi phòng.</summary>
    public const string MsgRoomChangeWithoutDates = "Không đổi ngày thì đổi phòng bằng chức năng Xếp phòng (phòng-đơn đã đặt) hoặc Đổi phòng (phòng-đơn đã Check-in)";
    public const string MsgNotYetArrival = "Chưa đến ngày nhận phòng";
    public const string MsgOnlyCreator = "Chỉ người tạo đơn hoặc quản trị viên được huỷ đơn tạm giữ";
    public const string MsgActualAfterNow = "Giờ rời thực không được sau giờ hiện tại";
    public const string MsgActualBeforeIn = "Giờ rời thực không được trước giờ vào thực";
    public const string MsgActualLocked = "Phòng đã ghi tiền giờ hoặc phụ phí về muộn; huỷ khoản đó ở Folio rồi mới đổi giờ trả";

    /// <summary>Câu chặn đêm bị cắt đã có tiền phòng (R-06-04-14, R-06-07-23) — nguyên văn SRS.</summary>
    public static string MsgNightHasCharge(DateTime night)
        => $"Đêm {ReservationRules.ShowDate(night)} đã có giao dịch tiền phòng. Huỷ giao dịch tiền phòng của đêm đó (hoặc điều chỉnh sau đóng ngày) trước khi rút ngắn.";

    /// <summary>Câu ERR-DAY (R-06-04-8): ngày hệ thống đã đổi giữa lúc mở hộp và lúc lưu.</summary>
    public static string MsgDayChanged(DateTime expected, DateTime actual)
        => $"Ngày hệ thống đã đổi từ {ReservationRules.ShowDate(expected)} sang {ReservationRules.ShowDate(actual)}. Tải lại màn hình rồi làm lại.";

    /// <summary>
    /// Lý do (D85, R-06-04-10, R-06-06-7, R-06-07-9, R-06-08-22): cắt khoảng trắng đầu cuối; trống sau khi cắt coi như trống; tối đa 500 ký tự sau khi cắt (xuống dòng tính vào độ dài).
    /// Trả câu lỗi khi <paramref name="required"/> mà trống, hoặc khi quá dài; null khi hợp lệ.
    /// </summary>
    public static string? CheckReason(string? raw, bool required, out string? cleaned)
    {
        cleaned = string.IsNullOrWhiteSpace(raw) ? null : raw.Trim();
        if (cleaned is null)
            return required ? MsgReasonRequired : null;
        return cleaned.Length > ReasonMaxLength ? MsgReasonTooLong : null;
    }

    /// <summary>
    /// Dấu phiên bản (R-06-04-7): <c>ExpectedUpdatedDate</c> do giao diện gửi khớp <c>UpdatedDate</c> đang lưu — cả hai trống, hoặc cùng tới mili giây (độ chính xác khác nhau của JSON / CSDL không làm lệch).
    /// </summary>
    public static bool SameStamp(DateTime? expected, DateTime? actual)
    {
        if (expected is null || actual is null)
            return expected is null && actual is null;
        return Math.Abs((expected.Value - actual.Value).TotalMilliseconds) < 1;
    }

    /// <summary>Số khách hợp lệ 0…100 (R-06-04-26); trống = không đổi.</summary>
    public static bool GuestCountValid(int? value) => value is null or >= 0 and <= GuestMax;

    /// <summary>Các đêm [<paramref name="from"/>, <paramref name="to"/>) theo phần ngày.</summary>
    public static List<DateTime> Nights(DateTime from, DateTime to)
    {
        var nights = new List<DateTime>();
        for (var night = from.Date; night < to.Date; night = night.AddDays(1))
            nights.Add(night);
        return nights;
    }

    /// <summary>
    /// Câu <c>THIEU_GIA</c> của đêm MỚI ở Đổi ngày / gia hạn (R-06-04-13) và đêm bù lúc Check-in (R-06-05-16) — nơi KHÔNG có ô nhập giá (decisions #97, điều phối chốt 2026-12-04):
    /// «Chưa có giá trong bảng giá cho loại [tên] đêm dd/MM — cập nhật bảng giá rồi thử lại». Tạo đơn / Thêm phòng (có ✎ giá tay) giữ câu cũ «… hoặc nhập giá thủ công».
    /// </summary>
    public static string MsgMissingTablePrice(string? typeName, DateTime night)
        => $"Chưa có giá trong bảng giá cho loại {typeName} đêm {night.ToString("dd/MM", CultureInfo.InvariantCulture)} — cập nhật bảng giá rồi thử lại";

    /// <summary>Kế hoạch ngày trả khi Check-out (R-06-07-20, -24, -26, -27, -30).</summary>
    /// <param name="CheckoutDate">Ngày trả truyền cho GATE-03 và ghi vào phần ngày của <c>CheckOutTime</c>.</param>
    /// <param name="IsEarly">Rời sớm (thuê ngày, ngày trả &gt; ngày hệ thống + 1).</param>
    /// <param name="SameDay">Ra trong ngày nhận phòng (0 đêm).</param>
    /// <param name="CutNights">Các đêm bị cắt (rời sớm) hoặc bị bỏ (0 đêm).</param>
    public sealed record CheckoutPlan(DateTime CheckoutDate, bool IsEarly, bool SameDay, List<DateTime> CutNights);

    /// <summary>
    /// Tính <see cref="CheckoutPlan"/>: thuê giờ ⇒ giữ ngày trả, không cắt; công tắc Ra trong ngày nhận phòng (chỉ thuê ngày và ngày hệ thống = ngày nhận) ⇒ ngày trả = ngày nhận, bỏ mọi đêm;
    /// thuê ngày có ngày trả &gt; ngày hệ thống + 1 ⇒ rời sớm, ngày trả = ngày hệ thống + 1 (không bao giờ về 0 đêm), cắt các đêm từ ngày hệ thống + 1 tới trước ngày trả cũ.
    /// Trả null khi bật công tắc mà không đủ điều kiện.
    /// </summary>
    public static CheckoutPlan? PlanCheckout(ERentalType rental, DateTime checkIn, DateTime checkOut, DateTime systemDate, bool sameDayRequested)
    {
        var day = systemDate.Date;
        if (rental == ERentalType.Hour)
            return sameDayRequested ? null : new CheckoutPlan(checkOut.Date, false, false, []);
        if (sameDayRequested)
            return checkIn.Date == day ? new CheckoutPlan(checkIn.Date, false, true, Nights(checkIn, checkOut)) : null;
        if (checkOut.Date > day.AddDays(1))
            return new CheckoutPlan(day.AddDays(1), true, false, Nights(day.AddDays(1), checkOut));
        return new CheckoutPlan(checkOut.Date, false, false, []);
    }

    /// <summary>Thay phần ngày của <paramref name="time"/> bằng <paramref name="day"/>, giữ phần giờ (R-06-07-22, R-06-04-23).</summary>
    public static DateTime WithDate(DateTime time, DateTime day) => day.Date + time.TimeOfDay;

    /// <summary>
    /// Bill đích mặc định của phí huỷ (R-06-08-14, DC-17): trong các bill của Folio phòng-đơn bị huỷ và sổ quỹ chung, bill có cờ cọc (<c>HasDeposit</c>) có số dư NHỎ NHẤT; bằng nhau thì Folio phòng-đơn
    /// trước sổ quỹ chung rồi trang nhỏ hơn; không bill nào có cờ ⇒ trang 1 của Folio phòng-đơn bị huỷ.
    /// </summary>
    public static (int? FolioReservationRoomId, int Page) DefaultFeeTarget(IEnumerable<FolioBillBalance> bills, int reservationRoomId)
    {
        var pick = bills.Where(x => x.HasDeposit && (x.FolioReservationRoomId == reservationRoomId || x.FolioReservationRoomId is null))
            .OrderBy(x => x.Balance).ThenBy(x => x.FolioReservationRoomId is null ? 1 : 0).ThenBy(x => x.Page).FirstOrDefault();
        return pick is null ? (reservationRoomId, 1) : (pick.FolioReservationRoomId, pick.Page);
    }

    /// <summary>Phí gợi ý (R-06-08-9): giá trị tuyệt đối của số dư âm của bill đích; bill đích không âm ⇒ 0.</summary>
    public static decimal SuggestedFee(decimal targetBalance) => targetBalance < 0 ? -targetBalance : 0;

    /// <summary>Số nguyên đồng 1…9.999.999.999.999 (R-06-08-13).</summary>
    public static bool FeeValid(decimal? fee) => fee is { } value && value >= 1 && value <= MaxFee && value == decimal.Truncate(value);

    /// <summary>Hiển thị số tiền dạng 1,155,000 trong câu thông báo.</summary>
    public static string Money(decimal value) => value.ToString("#,##0", CultureInfo.InvariantCulture);

    /// <summary>
    /// Hàm làm gì: số tiền nguyên đồng dạng tiếng Việt «500.000» (dấu chấm ngăn nghìn — review Tạo đơn #27: nhật ký đặt cọc lúc tạo đơn). Định dạng cố định, KHÔNG theo văn hoá của máy chủ.
    /// Tham số: số tiền. Trả về: chuỗi. Tác dụng phụ: không.
    /// </summary>
    public static string MoneyVi(decimal value) => Money(value).Replace(',', '.');
}
