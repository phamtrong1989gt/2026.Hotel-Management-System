using System.Globalization;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hằng và hàm thuần của module Đặt phòng (MOD-06 đợt 1; F-06-01, 02, 03, 05, 09): mã lỗi, câu thông báo theo SRS, kiểm đầu vào (khoảng ngày, trang, người đặt), trạng thái giấy tờ, số đêm, khoảng chiếm phòng.
/// Câu chữ nguyên văn SRS; câu do AI đặt gắn <c>[AI-PROPOSED]</c> ở decisions.
/// </summary>
public static class ReservationRules
{
    public const int DefaultPageSize = 50;
    public const int MaxRangeDays = 366;
    public const int MinKeywordLength = 2;
    public const int MaxKeywordLength = 100;
    public const int LockGraceSeconds = 5;
    /// <summary>Trần số đêm của một dòng / một lần tra Tồn, giá: 366 (R-06-01-7, A-109).</summary>
    public const int MaxStayNights = 366;
    public const decimal MaxPrice = 9999999999999m;
    public const int MaxMissingNights = 20;

    public const string CodeErrDay = "ERR-DAY";
    public const string CodeErrBusy = "ERR-BUSY";
    public const string CodeErrRoom = "ERR-ROOM";
    public const string CodeErrLimit = "ERR-LIMIT";
    public const string CodeNoSystemDate = "NO_SYSTEM_DATE";
    public const string CodeMissingPrice = "THIEU_GIA";
    public const string CodeMissingTier = "THIEU_MOC_GIO";
    public const string CodeHoldBlocked = "DON_TAM_GIU";
    public const string CodeNoRoomBinding = "THIEU_GAN_TIEN_PHONG";
    public const string CodeNoGuest = "THIEU_KHACH";
    public const string CodeMissingDocument = "THIEU_GIAY_TO";
    public const string CodeRoomRequired = "ROOM_REQUIRED";
    public const string CodeRoomUnusable = "ROOM_UNUSABLE";
    public const string CodeDateMismatch = "CHECKIN_DATE_MISMATCH";
    public const string CodeLastGuest = "LAST_GUEST";
    public const string ReasonStateChanged = "STATE_CHANGED";

    public const string DocEnough = "Enough";
    public const string DocNoDocument = "NoDocument";
    public const string DocMissing = "Missing";

    public const string KindIn = "VAO";
    public const string KindOut = "ROI";
    public const string KindNoId = "DOI_NO_ID_DOCUMENT";

    public const string MsgNotFound = "Dữ liệu không tồn tại";
    public const string MsgPageSize = "Số dòng mỗi trang chỉ nhận 20, 50 hoặc 100";
    public const string MsgSearchShort = "Nhập ít nhất 2 ký tự";
    public const string MsgSearchLong = "Từ khoá tối đa 100 ký tự";
    public const string MsgRangeIncomplete = "Nhập đủ từ ngày và đến ngày";
    public const string MsgRangeReversed = "Đến ngày không được nhỏ hơn từ ngày";
    public const string MsgRangeTooLong = "Khoảng ngày tối đa 366 ngày";
    public const string MsgStayTooLong = "Khoảng ngày tối đa 366 ngày";
    public const string MsgCustomerAnonymizedOrderer = "Hồ sơ khách của người đặt đã ẩn danh hoá hoặc đã gộp, chọn khách khác";
    public const string MsgExportTooMany = "Số dòng vượt giới hạn xuất của đơn; thu hẹp bộ lọc";
    public const string MsgNoSystemDate = "Khách sạn chưa có ngày hệ thống";
    public const string MsgBusy = "Hệ thống đang đóng ngày, thử lại sau ít phút.";
    public const string MsgStateChanged = "Trạng thái đã thay đổi so với lúc bạn mở. Tải lại rồi làm lại.";
    public const string MsgHotelMismatch = "Đối tác, nhóm nguồn khách hoặc khách không thuộc khách sạn này";
    public const string MsgRoomOtherHotel = "Phòng không thuộc khách sạn này";
    public const string MsgOrdererNameRequired = "Họ tên người đặt không được để trống";
    public const string MsgOrdererContact = "Hãy nhập điện thoại hoặc email của người đặt";
    public const string MsgPhoneInvalid = "Điện thoại người đặt chỉ gồm chữ số, dấu cộng, dấu cách, dấu gạch ngang, dấu chấm, dấu ngoặc và dài tối đa 20 ký tự";
    public const string MsgEmailInvalid = "Email người đặt không đúng định dạng hoặc dài quá 100 ký tự";
    public const string MsgPartnerRequired = "Đối tác không được để trống";
    public const string MsgPaymentRequired = "Bạn chưa chọn hình thức thanh toán";
    public const string MsgPaymentInvalid = "Hình thức thanh toán không dùng được";
    public const string MsgBookingStatusInvalid = "Nguồn đặt phòng không dùng được";
    public const string MsgRentalRequired = "Hình thức thuê không được để trống";
    public const string MsgLinesRequired = "Chọn ít nhất một phòng";
    public const string MsgRoomTypeInvalid = "Loại phòng không dùng được";
    public const string MsgAdults = "Số khách từ 0 đến 100";
    public const string MsgCheckInPast = "Ngày nhận không được nhỏ hơn ngày hệ thống";
    public const string MsgCheckOutDay = "Ngày trả phải sau ngày nhận";
    public const string MsgCheckOutHour = "Giờ trả phải sau giờ nhận";
    public const string MsgManualReason = "Lý do không được để trống";
    public const string MsgManualPrice = "Giá nhập tay từ 0 đến 9.999.999.999.999 đồng";
    public const string MsgManualNotForHour = "Giá nhập tay chỉ áp cho thuê theo ngày";
    public const string MsgHoldPast = "Hạn giữ phòng không được nhỏ hơn thời điểm hiện tại";
    public const string MsgOnlineCodeTooLong = "Mã đặt phòng trực tuyến tối đa 100 ký tự";
    public const string MsgRoomInactive = "Phòng {0} đã ngừng sử dụng";
    public const string MsgRoomType = "Phòng {0} không cùng loại với phòng-đơn";
    public const string MsgRoomBlocked = "Phòng {0} đang {1} trong khoảng {2} đến {3}";
    public const string MsgRoomTaken = "Phòng vừa được giữ bởi đơn khác. Chọn phòng khác.";
    public const string MsgNotAssignable = "Phòng-đơn không còn ở trạng thái Đã đặt nên không xếp phòng được";
    public const string MsgNoEmptyRooms = "Không còn phòng trống đúng loại và khoảng ngày";
    public const string MsgRoomRequired = "Bạn chưa chọn phòng cho đơn";
    public const string MsgHoldBlocked = "Đơn đang tạm giữ, hãy xác nhận đặt phòng trước khi Check-in";
    public const string MsgDateMismatch = "Ngày checkIn phải bằng ngày hệ thống";
    public const string MsgNoGuest = "Phòng-đơn chưa có khách trong phòng. Hãy thêm ít nhất một khách trước khi Check-in.";
    public const string MsgRoomChangedType = "Phòng đã đổi loại, hãy xếp lại phòng hoặc đổi loại phòng";
    public const string MsgRoomOutOfUse = "Phòng đã ngừng sử dụng";
    public const string MsgNoBindingDay = "Khách sạn chưa cấu hình dịch vụ Tiền phòng theo ngày";
    public const string MsgNoBindingHour = "Khách sạn chưa cấu hình dịch vụ Tiền phòng theo giờ";
    public const string MsgCustomerOtherHotel = "Khách không thuộc khách sạn này";
    public const string MsgCustomerAnonymized = "Hồ sơ khách đã ẩn danh hoá, chọn khách khác";
    public const string MsgAlreadyInRoom = "Khách đang ở phòng-đơn này";
    public const string MsgAlreadyRemoved = "Khách đã được gỡ khỏi phòng";
    public const string MsgNoIdNotAllowed = "Khách đã có số giấy tờ và loại giấy tờ nên không cần tick Không có giấy tờ";
    public const string MsgGuestWriteDenied = "Phòng-đơn đã đóng, chỉ xem danh sách khách";
    public const string MsgHintMissingGuest = "Phòng-đơn chưa có khách trong phòng. Cần ít nhất một khách mới Check-in được.";
    public const string MsgTimeInAfterNow = "Giờ vào không được sau giờ hiện tại";
    public const string MsgTimeInAfterPlanned = "Giờ vào không được sau giờ trả dự kiến của phòng-đơn";
    public const string MsgTimeInBeforeArrival = "Giờ vào không được trước ngày nhận phòng";
    public const string MsgTimeOutAfterNow = "Giờ rời không được sau giờ hiện tại";
    public const string MsgTimeOutAfterPlanned = "Giờ rời không được sau giờ trả dự kiến của phòng-đơn";
    public const string MsgTimeOutBeforeIn = "Giờ rời không được nhỏ hơn giờ vào";

    private static readonly char[] _phoneChars = "0123456789+ -.()".ToCharArray();

    /// <summary>Số đêm của khoảng [from, to) (thuê giờ cùng ngày = 0) vượt trần 366 đêm (A-109).</summary>
    public static bool StayTooLong(DateTime from, DateTime to) => (to.Date - from.Date).TotalDays > MaxStayNights;

    /// <summary>Cỡ trang chỉ nhận 20, 50, 100 (R-06-01-3); 0 / không gửi = mặc định 50. Trả câu lỗi hoặc null.</summary>
    public static string? CheckPageSize(int pageSize) => pageSize is 0 or 20 or 50 or 100 ? null : MsgPageSize;

    /// <summary>Cỡ trang hiệu lực.</summary>
    public static int EffectivePageSize(int pageSize) => pageSize == 0 ? DefaultPageSize : pageSize;

    /// <summary>Từ khoá đã cắt: dưới 2 ký tự ⇒ null (chưa tìm, danh sách giữ nguyên); quá 100 ⇒ lỗi (R-06-01-5).</summary>
    public static string? CheckKeyword(string? raw, out string? keyword)
    {
        keyword = null;
        var text = (raw ?? string.Empty).Trim();
        if (text.Length > MaxKeywordLength)
            return MsgSearchLong;
        keyword = text.Length >= MinKeywordLength ? text : null;
        return null;
    }

    /// <summary>Dãy chữ số của từ khoá khi có từ 2 chữ số trở lên (R-06-01-6); không thì null.</summary>
    public static string? PhoneDigits(string? keyword)
    {
        var digits = new string((keyword ?? string.Empty).Where(char.IsAsciiDigit).ToArray());
        return digits.Length >= 2 ? digits : null;
    }

    /// <summary>Khoảng ngày: trống cả hai hoặc đủ hai đầu, không đảo, ≤ 366 ngày (hai đầu tính cả, R-06-01-7).</summary>
    public static string? CheckRange(DateOnly? from, DateOnly? to)
    {
        if (from is null && to is null)
            return null;
        if (from is null || to is null)
            return MsgRangeIncomplete;
        if (to < from)
            return MsgRangeReversed;
        return to.Value.DayNumber - from.Value.DayNumber + 1 > MaxRangeDays ? MsgRangeTooLong : null;
    }

    /// <summary>Họ tên người đặt đã cắt (bắt buộc, ≤ 100).</summary>
    public static string? CheckOrdererName(string? name, out string cleaned)
    {
        cleaned = (name ?? string.Empty).Trim();
        if (cleaned.Length == 0)
            return MsgOrdererNameRequired;
        return cleaned.Length > 100 ? "Tối đa 100 ký tự" : null;
    }

    /// <summary>Điện thoại: chỉ chữ số, +, dấu cách, gạch ngang, chấm, ngoặc; ≤ 20; chuẩn hoá còn toàn chữ số (R-06-02-19). Trống ⇒ hợp lệ (null).</summary>
    public static string? CheckPhone(string? phone, out string? cleaned)
    {
        cleaned = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        if (cleaned is null)
            return null;
        if (cleaned.Length > 20 || cleaned.Any(c => !_phoneChars.Contains(c)))
            return MsgPhoneInvalid;
        var stripped = new string(cleaned.Where(c => c is not (' ' or '.' or '-' or '(' or ')')).ToArray());
        if (stripped.StartsWith('+')) stripped = stripped[1..];
        else if (stripped.StartsWith("00", StringComparison.Ordinal)) stripped = stripped[2..];
        else if (stripped.StartsWith('0')) stripped = "84" + stripped[1..];
        return stripped.Length > 0 && stripped.All(char.IsAsciiDigit) ? null : MsgPhoneInvalid;
    }

    /// <summary>Số chữ số sau chuẩn hoá của một điện thoại hợp lệ (cảnh báo mềm ngoài 9…15).</summary>
    public static int NormalizedDigits(string phone)
    {
        var stripped = new string(phone.Where(char.IsAsciiDigit).ToArray());
        return phone.TrimStart().StartsWith('+') || !stripped.StartsWith('0') ? stripped.Length : stripped.Length;
    }

    /// <summary>Email: đúng một @, hai phía không trống, phía sau có dấu chấm không ở đầu / cuối, không khoảng trắng, ≤ 100.</summary>
    public static string? CheckEmail(string? email, out string? cleaned)
    {
        cleaned = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        if (cleaned is null)
            return null;
        if (cleaned.Length > 100 || cleaned.Any(char.IsWhiteSpace) || cleaned.Count(c => c == '@') != 1)
            return MsgEmailInvalid;
        var at = cleaned.IndexOf('@');
        var domain = cleaned[(at + 1)..];
        return at == 0 || domain.Length == 0 || !domain.Contains('.') || domain.StartsWith('.') || domain.EndsWith('.') ? MsgEmailInvalid : null;
    }

    /// <summary>Mã đặt phòng <c>BK-&lt;năm&gt;-&lt;số ≥ 5 chữ số&gt;</c> (R-06-02-14).</summary>
    public static string FormatBookingReference(int year, int sequence)
        => "BK-" + year.ToString("D4", CultureInfo.InvariantCulture) + "-" + sequence.ToString("D5", CultureInfo.InvariantCulture);

    /// <summary>Số đêm TÍNH RA: thuê ngày = số ngày giữa hai ngày; thuê giờ = 0 (R-06-02-6, Q-63).</summary>
    public static int Nights(ERentalType rental, DateTime checkIn, DateTime checkOut)
        => rental == ERentalType.Day ? Math.Max((checkOut.Date - checkIn.Date).Days, 0) : 0;

    /// <summary>Trạng thái giấy tờ tính ra (R-06-09-20): Đủ khi có số VÀ loại; Không có giấy tờ khi chưa đủ và đã tick; ngược lại Thiếu kèm lý do.</summary>
    public static (string State, string? Reason) DocumentOf(string? card, EIdentificationType? type, bool noIdDocument)
    {
        var hasCard = !string.IsNullOrWhiteSpace(card);
        if (hasCard && type is not null)
            return (DocEnough, null);
        if (noIdDocument)
            return (DocNoDocument, null);
        var reason = hasCard ? "thiếu loại giấy tờ" : type is null ? "thiếu số và loại giấy tờ" : "thiếu số giấy tờ";
        return (DocMissing, reason);
    }

    /// <summary>Hai khoảng chiếm [aFrom, aTo) và [bFrom, bTo) giao nhau tính cả đệm dọn phòng (R-06-03-7).</summary>
    public static bool Overlaps(DateTime aFrom, DateTime aTo, DateTime bFrom, DateTime bTo, int bufferMinutes)
    {
        var buffer = TimeSpan.FromMinutes(Math.Max(bufferMinutes, 0));
        return aFrom < bTo + buffer && bFrom < aTo + buffer;
    }

    /// <summary>Ghép ngày với giờ chuẩn <c>HH:mm</c> của khách sạn; sai định dạng ⇒ 00:00.</summary>
    public static DateTime WithStandardTime(DateTime day, string? standard)
        => TimeSpan.TryParseExact(standard, "hh\\:mm", CultureInfo.InvariantCulture, out var time) ? day.Date + time : day.Date;

    /// <summary>Thời hạn chờ khoá = (CF-31 hoặc 60) + 5 giây (R-06-02-16).</summary>
    public static TimeSpan LockTimeout(int? gateRunTimeoutSeconds) => TimeSpan.FromSeconds((gateRunTimeoutSeconds ?? 60) + LockGraceSeconds);

    /// <summary>Ngày hệ thống dạng <c>yyyy-MM-dd</c>.</summary>
    public static string FormatDate(DateTime day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>Đọc <c>yyyy-MM-dd</c>; sai ⇒ false.</summary>
    public static bool TryParseDate(string? text, out DateTime day)
        => DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);

    /// <summary>Ngày hiển thị dd/MM/yyyy trong câu thông báo.</summary>
    public static string ShowDate(DateTime day) => day.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
}
