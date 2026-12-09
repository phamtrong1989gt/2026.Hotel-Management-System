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

    /// <summary>
    /// Số phòng yêu cầu của một loại vượt Tồn THẬT ở một đêm (ĐỔI 2026-12-04 theo dev «phòng nào không đủ thì KHÔNG THỂ tạo đơn được», decisions #95): chặn Tạo đơn (theo loại / theo phòng), Thêm phòng,
    /// đổi ngày làm dài thêm / gia hạn, đổi loại phòng, hoàn tác Huỷ / NoShow. Thay cảnh báo «Vượt [N] phòng trống» và <c>ERR-LIMIT</c> theo CF-16 (<c>Hotel.OverbookingLimit</c> KHÔNG còn nới).
    /// </summary>
    public const string CodeNoRooms = "HET_PHONG";
    /// <summary>Xung đột trạng thái KHÔNG lưu theo RequestId (vd ca vừa đóng giữa lúc ghi cọc — R-06-02-38): giao diện sinh mã mới.</summary>
    public const string CodeErrState = "ERR-STATE";
    public const string CodeNotFound = "NOT_FOUND";
    public const string CodeNoSystemDate = "NO_SYSTEM_DATE";
    public const string CodeMissingPrice = "THIEU_GIA";
    public const string CodeMissingTier = "THIEU_MOC_GIO";
    /// <summary>
    /// Lệnh mang giá nhập tay (<c>UseManualPrice</c> — một giá hoặc lưới giá theo đêm) mà người gọi KHÔNG giữ quyền <c>Reservation/SetManualPrice</c> (dev chốt 2026-12-04, review Tạo đơn #1 —
    /// M06-F02-SET_MANUAL_PRICE, R-06-02-12; sso-122): từ chối TRƯỚC mọi khoá / lần ghi (Tạo đơn K01, Thêm phòng K03). Không lưu theo RequestId.
    /// </summary>
    public const string CodeManualPriceForbidden = "MANUAL_PRICE_FORBIDDEN";

    /// <summary>
    /// Lưới giá nhập tay theo đêm (<c>Lines[i].ManualPrices</c>) có HAI mục cùng một đêm (SỬA 2026-12-04 theo review độc lập — decisions #106 mục 7; trước đây ném «lỗi hệ thống» ở bước dựng giá):
    /// từ chối ở kiểm đầu vào TRƯỚC khoá, gắn ô <c>Lines[i].ManualPrice</c>; không ghi, không lưu theo RequestId, không log Error.
    /// </summary>
    public const string CodeManualPriceDuplicateNight = "GIA_TAY_TRUNG_DEM";
    public const string CodeHoldBlocked = "DON_TAM_GIU";
    public const string CodeNoRoomBinding = "THIEU_GAN_TIEN_PHONG";
    public const string CodeNoGuest = "THIEU_KHACH";
    public const string CodeMissingDocument = "THIEU_GIAY_TO";
    public const string CodeRoomRequired = "ROOM_REQUIRED";
    public const string CodeRoomUnusable = "ROOM_UNUSABLE";
    public const string CodeDateMismatch = "CHECKIN_DATE_MISMATCH";
    public const string CodeLastGuest = "LAST_GUEST";
    /// <summary>Tạo đơn: đối tác không thuộc nhóm đối tác gửi lên (dev chốt 2026-12-03, thay R-06-02-5).</summary>
    public const string CodePartnerNotInGroup = "PARTNER_NOT_IN_GROUP";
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
    public const string MsgHotelMismatch = "Đối tác, nhóm đối tác hoặc khách không thuộc khách sạn này";
    /// <summary>Tham chiếu (đối tác, nhóm, phòng, loại phòng, khách…) thuộc khách sạn KHÁC — câu chung của <c>HOTEL_MISMATCH</c> khi lớp phạm vi chặn (A-146).</summary>
    public const string MsgReferenceOtherHotel = "Dữ liệu được chọn không thuộc khách sạn đang làm việc. Tải lại rồi chọn lại.";
    public const string MsgPartnerGroupInactive = "Nhóm đối tác đã ngừng sử dụng";
    public const string MsgPartnerInactive = "Đối tác đã ngừng sử dụng";
    public const string MsgPartnerGone ="Đối tác không còn tồn tại. Chọn đối tác khác.";
    public const string MsgPartnerGroupGone = "Nhóm đối tác không còn tồn tại. Chọn nhóm khác.";
    /// <summary>Đối tác gửi lên không thuộc nhóm đối tác đã chọn (dev chốt 2026-12-03 — nhóm chọn trước, đối tác lọc theo nhóm; thay R-06-02-5). Lỗi dưới ô Đối tác.</summary>
    public const string MsgPartnerNotInGroup = "Đối tác không thuộc nhóm đối tác đã chọn. Chọn lại đối tác.";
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

    /// <summary>Câu lỗi lưới giá tay có hai giá cho cùng một đêm (decisions #106 mục 7).</summary>
    /// <param name="night">Đêm bị trùng.</param>
    /// <returns>Câu lỗi gắn ô giá tay của dòng.</returns>
    public static string MsgManualPriceDuplicateNight(DateTime night) => $"Đêm {ShowDate(night)} có hơn một giá nhập tay, mỗi đêm chỉ nhập một giá";
    public const string MsgManualPriceForbidden = "Bạn không có quyền nhập giá tay. Bỏ giá tay để dùng giá bảng giá, hoặc nhờ người có quyền «Nhập giá tay».";
    public const string MsgDepositAmount = "Số tiền cọc phải là số nguyên đồng lớn hơn 0, tối đa 9.999.999.999.999";
    public const string MsgDepositServiceRequired = "Chọn phương thức cọc";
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
    /// <summary>#112: CMD-04 trả «Created» mà không có mã hồ sơ — không gán, báo thử lại (không im lặng coi là xong).</summary>
    public const string MsgGuestNotCreated = "Chưa tạo được hồ sơ khách nên chưa thêm vào phòng. Bấm lại để thử.";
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

    /// <summary>Giờ nhận chuẩn mặc định khi khách sạn chưa cấu hình / cấu hình hỏng (CF-07 — cùng mặc định FE <c>defaultStay</c>).</summary>
    public static readonly TimeOnly DefaultStdCheckIn = new(14, 0);

    /// <summary>Giờ trả chuẩn mặc định khi khách sạn chưa cấu hình / cấu hình hỏng (CF-07).</summary>
    public static readonly TimeOnly DefaultStdCheckOut = new(12, 0);

    /// <summary>
    /// Hàm làm gì: giờ nhận / trả CHUẨN của khách sạn (CF-07 <c>Hotel.SettingCheckInTime</c> / <c>SettingCheckOutTime</c>, «HH:mm»); trống / sai ⇒ 14:00 / 12:00.
    /// Tham số: hai chuỗi cấu hình. Trả về: (giờ nhận, giờ trả). Tác dụng phụ: không.
    /// </summary>
    public static (TimeOnly In, TimeOnly Out) StandardTimes(string? settingIn, string? settingOut)
        => (TimeOnly.TryParse(settingIn, CultureInfo.InvariantCulture, out var stdIn) ? stdIn : DefaultStdCheckIn,
            TimeOnly.TryParse(settingOut, CultureInfo.InvariantCulture, out var stdOut) ? stdOut : DefaultStdCheckOut);

    /// <summary>
    /// Hàm làm gì: mốc nhận / trả của phòng-đơn THUÊ NGÀY lúc đặt (ĐỔI 2026-12-04 theo dev, decisions #103 — THAY #98 «không cho nhập giờ»: «cho phép chọn giờ thủ công, chỉ là để
    /// MẶC ĐỊNH được lấy từ cấu hình»): DÙNG giờ client gửi; CHỈ khi thiếu giờ (phần giờ = 00:00 — client cũ / chỉ gửi ngày [AI-PROPOSED]) mới lấy giờ CHUẨN CF-07. Thuê GIỜ ⇒ giữ nguyên.
    /// Tham số: kiểu thuê; mốc client gửi; giờ chuẩn. Trả về: mốc dùng để kiểm và ghi. Tác dụng phụ: không.
    /// </summary>
    public static DateTime StayStamp(ERentalType rental, DateTime sent, TimeOnly standard)
        => rental == ERentalType.Day && sent.TimeOfDay == TimeSpan.Zero ? sent.Date + standard.ToTimeSpan() : sent;

    /// <summary>
    /// Hàm làm gì: mốc nhận / trả khi SỬA phòng-đơn (EditRoom — ĐỔI 2026-12-04 theo dev, decisions #103 thay #98): thuê NGÀY ⇒ DÙNG giờ client gửi; thiếu giờ (00:00) ⇒ ngày giữ nguyên thì
    /// giữ mốc đang lưu, đổi ngày thì ngày mới + giờ CHUẨN. Thuê GIỜ ⇒ giữ mốc client gửi. Tham số: kiểu thuê; mốc gửi; mốc đang lưu; giờ chuẩn.
    /// Trả về: mốc dùng để kiểm và ghi. Tác dụng phụ: không.
    /// </summary>
    public static DateTime EditStamp(ERentalType rental, DateTime sent, DateTime stored, TimeOnly standard)
        => rental != ERentalType.Day || sent.TimeOfDay != TimeSpan.Zero ? sent : sent.Date == stored.Date ? stored : sent.Date + standard.ToTimeSpan();

    /// <summary>
    /// Hàm làm gì: tên trường lỗi của MỘT dòng loại phòng trong lệnh tạo đơn — «Lines[i].&lt;Thuộc tính&gt;» (review Tạo đơn #5 / #6: giao diện gắn lỗi vào đúng ô của dòng i).
    /// Tham số: chỉ số dòng (0-based) của <c>CreateReservationCommand.Lines</c>; tên thuộc tính của <c>CreateReservationRoomLine</c>. Trả về: chuỗi trường. Tác dụng phụ: không.
    /// </summary>
    public static string LineField(int index, string property) => $"Lines[{index}].{property}";

    /// <summary>
    /// Hàm làm gì: tách «Lines[i].&lt;Thuộc tính&gt;» lấy tên thuộc tính (đường theo phòng của Sơ đồ phòng dùng lệnh PHẲNG — mọi dòng cùng giá trị). Tham số: trường lỗi máy chủ.
    /// Trả về: tên thuộc tính, hoặc null khi trường không theo dạng đó. Tác dụng phụ: không.
    /// </summary>
    public static string? LineProperty(string? field)
    {
        if (field is null || !field.StartsWith("Lines[", StringComparison.Ordinal))
            return null;
        var dot = field.IndexOf("].", StringComparison.Ordinal);
        return dot < 0 ? null : field[(dot + 2)..];
    }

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

    /// <summary>
    /// Số chữ số sau chuẩn hoá của một điện thoại hợp lệ (cảnh báo mềm ngoài 9…15) — CÙNG quy tắc với <see cref="CheckPhone"/>: '+' đầu bỏ dấu cộng; '00' đầu bỏ hai số 0 (mã quốc tế);
    /// '0' đầu đổi thành mã 84 (số trong nước: thêm một chữ số); còn lại giữ nguyên (A-146, review R1 minor).
    /// </summary>
    public static int NormalizedDigits(string phone)
    {
        var digits = new string(phone.Where(char.IsAsciiDigit).ToArray());
        if (phone.TrimStart().StartsWith('+'))
            return digits.Length;
        if (digits.StartsWith("00", StringComparison.Ordinal))
            return digits.Length - 2;
        return digits.StartsWith('0') ? digits.Length + 1 : digits.Length;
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

    /// <summary>
    /// Hàm làm gì: câu <see cref="CodeNoRooms"/> theo dev 2026-12-04 — «Loại [tên] chỉ còn n phòng trống từ dd/MM đến dd/MM» (n âm do dữ liệu đã đặt vượt từ trước ⇒ 0);
    /// khoảng gói trong MỘT ngày (thuê giờ cùng ngày) ⇒ «… ngày dd/MM» [AI-PROPOSED: tránh «từ 05/12 đến 05/12»]. Tham số: tên loại, số trống nhỏ nhất của khoảng, ngày nhận, ngày trả. Tác dụng phụ: không.
    /// </summary>
    public static string MsgNoRooms(string? typeName, int available, DateTime from, DateTime to)
    {
        static string Short(DateTime day) => day.ToString("dd/MM", CultureInfo.InvariantCulture);
        var span = from.Date == to.Date ? $"ngày {Short(from)}" : $"từ {Short(from)} đến {Short(to)}";
        return $"Loại {typeName} chỉ còn {Math.Max(0, available)} phòng trống {span}";
    }
}
