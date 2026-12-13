using System.Globalization;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật thuần của module Ca làm việc (MOD-10 · F-10-01…06; module #26): hằng, mã lỗi, thông điệp theo SRS và các hàm kiểm / tính không chạm CSDL (kiểm đầu vào độc lập giao diện — R-10-01-22, R-10-02-36, R-10-04-16, R-10-06-16).
/// Câu chữ lấy từ cột «Ngoại lệ &amp; mã lỗi» của tệp chức năng; câu không có ở SRS đánh dấu [AI-PROPOSED] ở tệp chức năng.
/// </summary>
public static class ShiftRules
{
    /// <summary>Độ dài tối đa của lý do / ghi chú (BR-M10-103).</summary>
    public const int TextMaxLength = 500;

    /// <summary>Số tiền tối đa 13 chữ số (DC-11).</summary>
    public const decimal CashMax = 9_999_999_999_999m;

    /// <summary>Số giờ tối đa của ca khi chưa cấu hình (CF-45, R-10-06-9).</summary>
    public const int DefaultMaxShiftHours = 24;

    /// <summary>CF-44 khi khách sạn chưa lưu «Tham số ca»: MỘT két chung — chỉ một người giữ két tại một thời điểm (decisions #49; trước đó mặc định tắt).</summary>
    public const bool DefaultSharedCashDrawer = true;

    /// <summary>Số giây cộng thêm vào CF-31 khi chờ khoá chia sẻ <c>TimeSystem</c> (R-10-01-19).</summary>
    public const int LockGraceSeconds = 5;

    /// <summary>Số dòng mặc định mỗi trang (DC-14).</summary>
    public const int DefaultPageSize = 50;

    /// <summary>Số dòng tối đa mỗi trang (DC-14).</summary>
    public const int MaxPageSize = 100;

    /// <summary>Số dòng mặc định mỗi trang của «Chi tiết tiền mặt trong ca» (10 / 20 / 50 — decisions #52).</summary>
    public const int CashLinePageSize = 10;

    /// <summary>Số dòng tối đa mỗi trang của «Chi tiết tiền mặt trong ca».</summary>
    public const int CashLineMaxPageSize = 50;

    /// <summary>Số ký tự tối đa của một ô lọc chữ ở «Chi tiết tiền mặt trong ca».</summary>
    public const int CashLineFindMaxLength = 100;

    /// <summary>Mã: chờ khoá <c>TimeSystem</c> quá hạn.</summary>
    public const string CodeErrBusy = "ERR-BUSY";

    /// <summary>Mã: người dùng đã có ca chưa đóng (R-10-01-6).</summary>
    public const string CodeAlreadyOpen = "ALREADY_OPEN";

    /// <summary>Mã: két chung còn ca chưa đóng của người khác (R-10-01-11).</summary>
    public const string CodeSharedDrawerBusy = "SHARED_DRAWER_BUSY";

    /// <summary>Mã: ca định nghĩa đã ngừng dùng (R-10-01-16).</summary>
    public const string CodeDefinitionInactive = "SHIFT_DEFINITION_INACTIVE";

    /// <summary>Mã: người dùng chưa có ca chưa đóng (C2, Q-73).</summary>
    public const string CodeNoOpenShift = "CA_CHUA_MO";

    /// <summary>Mã: số mới bằng số hiện tại (R-10-01-26).</summary>
    public const string CodeNewEqualsOld = "NEW_EQUALS_OLD";

    /// <summary>Mã: còn khoản chi chờ xác nhận (R-10-02-15).</summary>
    public const string CodePendingPayout = "PENDING_PAYOUT";

    /// <summary>Mã: hết số lần đếm lại CF-20 (R-10-02-13).</summary>
    public const string CodeRecountLimit = "RECOUNT_LIMIT";

    /// <summary>Mã: người duyệt trùng chủ ca (R-10-03-4).</summary>
    public const string CodeSameUser = "SAME_USER";

    /// <summary>Mã: đóng cưỡng bức ca của chính mình (R-10-04-4).</summary>
    public const string CodeOwnShift = "OWN_SHIFT_BLOCKED";

    /// <summary>Mã: đóng cưỡng bức ca đang chờ duyệt đóng (R-10-04-5).</summary>
    public const string CodePendingCloseBlocked = "PENDING_CLOSE_BLOCKED";

    /// <summary>Mã nguyên nhân ERR-STATE: <c>ExpectedCash</c> đổi giữa lúc Xem và lúc Đóng (R-10-02-22).</summary>
    public const string ReasonExpectedCashChanged = "EXPECTED_CASH_DOI";

    /// <summary>Mã nguyên nhân ERR-STATE chung (trạng thái ca / yêu cầu đã đổi).</summary>
    public const string ReasonStateChanged = "STATE_CHANGED";

    /// <summary>Mã nguyên nhân ERR-STATE của lệnh Mở ca khi vi phạm chỉ mục duy nhất (R-10-01-7).</summary>
    public const string ReasonAlreadyOpen = "ALREADY_OPEN";

    /// <summary>Mã nguyên nhân ERR-STATE của lệnh Lưu cấu hình (R-10-06-13).</summary>
    public const string ReasonSettingChanged = "SETTING_CHANGED";

    /// <summary>Thông điệp ERR-STATE chung.</summary>
    public const string MsgStateFallback = "Trạng thái của ca đã thay đổi so với lúc bạn mở màn hình, vui lòng tải lại rồi làm lại.";

    /// <summary>Thông điệp ERR-BUSY.</summary>
    public const string MsgErrBusy = "Hệ thống đang đóng ngày, thử lại sau ít phút";

    /// <summary>Thông điệp ERR-STATE khi số liệu đổi giữa lúc gửi yêu cầu và lúc duyệt (R-10-03-8) [AI-PROPOSED].</summary>
    public const string MsgRequestDataChanged = "Số liệu của ca đã thay đổi so với yêu cầu; chủ ca cần rút yêu cầu và đếm lại.";

    /// <summary>Thông điệp khi chưa mở ca.</summary>
    public const string MsgNoOpenShift = "Bạn chưa mở ca";

    /// <summary>Thông điệp ghi chú dài quá 500 ký tự (R-10-01-22).</summary>
    public const string MsgOpenNoteTooLong = "Ghi chú tối đa 500 ký tự.";

    /// <summary>Thông điệp tiền đầu ca sai (R-10-01-8).</summary>
    public const string MsgOpeningCashInvalid = "Tiền mặt đầu ca phải là số nguyên từ 0 trở lên.";

    /// <summary>Thông điệp lý do sửa tiền đầu ca thiếu (R-10-01-26).</summary>
    public const string MsgEditReasonRequired = "Vui lòng nhập lý do sửa tiền đầu ca.";

    /// <summary>Thông điệp số mới bằng số cũ (R-10-01-26).</summary>
    public const string MsgNewEqualsOld = "Số mới phải khác số hiện tại.";

    /// <summary>Thông điệp ca định nghĩa không còn dùng (R-10-01-16).</summary>
    public const string MsgDefinitionInactive = "Ca đã chọn không còn dùng. Hãy chọn ca khác.";

    /// <summary>Thông điệp số đếm sai (R-10-02-6).</summary>
    public const string MsgCountedCashInvalid = "Vui lòng nhập tiền mặt cuối ca đếm thực tế.";

    /// <summary>Thông điệp thiếu lý do rút (R-10-02-29).</summary>
    public const string MsgWithdrawReasonRequired = "Vui lòng nhập lý do rút yêu cầu.";

    /// <summary>Thông điệp thiếu ghi chú duyệt (R-10-03-5).</summary>
    public const string MsgApproveNoteRequired = "Vui lòng nhập ghi chú duyệt.";

    /// <summary>Thông điệp thiếu lý do từ chối (R-10-03-5).</summary>
    public const string MsgRejectReasonRequired = "Vui lòng nhập lý do từ chối.";

    /// <summary>Thông điệp người duyệt trùng chủ ca (R-10-03-4).</summary>
    public const string MsgSameUser = "Người duyệt phải khác người đóng ca.";

    /// <summary>Thông điệp đóng cưỡng bức ca của chính mình (R-10-04-4).</summary>
    public const string MsgOwnShift = "Không đóng cưỡng bức ca của chính bạn, hãy dùng chức năng Đóng ca.";

    /// <summary>Thông điệp đóng cưỡng bức ca chờ duyệt (R-10-04-5).</summary>
    public const string MsgPendingCloseBlocked = "Ca đang chờ duyệt đóng, hãy duyệt hoặc từ chối yêu cầu trước.";

    /// <summary>Thông điệp thiếu lý do đóng cưỡng bức (R-10-04-7).</summary>
    public const string MsgForceReasonRequired = "Vui lòng nhập lý do đóng cưỡng bức.";

    /// <summary>Thông điệp số đếm sai của đóng cưỡng bức (R-10-04-6) [AI-PROPOSED].</summary>
    public const string MsgForceCountedInvalid = "Vui lòng nhập tiền mặt đếm thực tế.";

    /// <summary>Thông điệp ngưỡng sai (R-10-06-4).</summary>
    public const string MsgThresholdInvalid = "Ngưỡng chênh lệch phải là số nguyên từ 0 trở lên.";

    /// <summary>Thông điệp hạn mức chi sai (R-10-06-5).</summary>
    public const string MsgPayoutLimitInvalid = "Hạn mức chi phải là số nguyên từ 0 trở lên.";

    /// <summary>Thông điệp số lần đếm lại sai (R-10-06-6).</summary>
    public const string MsgMaxRecountInvalid = "Số lần đếm lại tối đa phải là số nguyên từ 0 đến 99.";

    /// <summary>Thông điệp số giờ tối đa sai (R-10-06-9).</summary>
    public const string MsgMaxShiftHoursInvalid = "Số giờ tối đa của ca phải là số nguyên từ 1 đến 168.";

    /// <summary>Thông điệp cấu hình đã bị người khác đổi (R-10-06-13).</summary>
    public const string MsgSettingChanged = "Cấu hình ca đã được người khác đổi, vui lòng tải lại rồi làm lại.";

    /// <summary>Thông điệp: danh sách giao dịch của ca chưa đóng ẩn với chính chủ ca (đếm mù, A-108 điểm 1).</summary>
    public const string MsgTransactionsHidden = "Danh sách giao dịch của ca ẩn tới khi đóng ca.";

    /// <summary>Thông điệp khoảng ngày sai (R-10-05-5).</summary>
    public const string MsgDateRange = "Đến ngày phải bằng hoặc sau Từ ngày.";

    /// <summary>Thông điệp lý do dài quá 500 ký tự.</summary>
    public const string MsgReasonTooLong = "Lý do tối đa 500 ký tự.";

    /// <summary>Thông điệp bộ lọc sai.</summary>
    public const string MsgFilterInvalid = "Bộ lọc không hợp lệ.";

    /// <summary>Câu chặn Mở ca khi đã có ca chưa đóng (R-10-01-6).</summary>
    /// <param name="openedAt">Giờ mở của ca chưa đóng.</param>
    /// <returns>Thông điệp hiển thị.</returns>
    public static string AlreadyOpenMessage(DateTime openedAt)
        => $"Bạn đang có ca chưa đóng từ {FormatTime(openedAt)}. Hãy đóng ca đó trước khi mở ca mới.";

    /// <summary>Câu chặn Mở ca khi két chung còn ca của người khác (R-10-01-11).</summary>
    /// <param name="userName">Tên chủ ca đang mở.</param>
    /// <param name="openedAt">Giờ mở ca đó.</param>
    /// <returns>Thông điệp hiển thị.</returns>
    public static string SharedDrawerMessage(string userName, DateTime openedAt)
        => $"Còn ca chưa đóng của {userName} từ {FormatTime(openedAt)}. Khách sạn dùng một két chung, hãy đóng ca đó trước khi mở ca mới.";

    /// <summary>Câu nhắc lý do khi tiền đầu ca khác số bàn giao (R-10-01-12).</summary>
    /// <param name="suggested">Số bàn giao.</param>
    /// <returns>Thông điệp hiển thị.</returns>
    public static string OpeningReasonMessage(decimal suggested) => $"Tiền đầu ca khác số bàn giao {FormatMoney(suggested)}, vui lòng nhập lý do.";

    /// <summary>Câu chặn khi còn khoản chi chờ xác nhận (R-10-02-15).</summary>
    /// <param name="count">Số khoản chờ.</param>
    /// <returns>Thông điệp hiển thị.</returns>
    public static string PendingPayoutMessage(int count) => $"Còn {count} khoản chi tiền mặt chờ xác nhận, chưa đóng được ca. Hãy nhờ người thứ hai xác nhận hoặc huỷ khoản.";

    /// <summary>Câu chặn khi hết số lần đếm lại (R-10-02-13).</summary>
    /// <param name="max">Số lần tối đa CF-20.</param>
    /// <returns>Thông điệp hiển thị.</returns>
    public static string RecountLimitMessage(int max) => $"Bạn đã đếm lại {max} lần, bằng số lần tối đa. Hãy liên hệ quản lý để đóng cưỡng bức ca.";

    /// <summary>Câu yêu cầu lý do khi chênh lệch khác 0 (R-10-02-21).</summary>
    /// <param name="difference">Chênh lệch.</param>
    /// <returns>Thông điệp hiển thị.</returns>
    public static string DifferenceReasonMessage(decimal difference) => $"Chênh lệch {FormatMoney(difference)} khác 0, vui lòng nhập lý do.";

    /// <summary>Câu báo vượt ngưỡng, cần người thứ hai duyệt (R-10-02-27).</summary>
    /// <param name="difference">Chênh lệch.</param>
    /// <param name="threshold">Ngưỡng CF-05.</param>
    /// <returns>Thông điệp hiển thị.</returns>
    public static string NeedsApprovalMessage(decimal difference, decimal threshold)
        => $"Chênh lệch {FormatMoney(difference)} vượt ngưỡng {FormatMoney(threshold)}, cần người thứ hai duyệt. Ca chưa đóng.";

    /// <summary>Câu cảnh báo ca mở quá giờ (R-10-01-30).</summary>
    /// <param name="hours">Số giờ tối đa của ca.</param>
    /// <returns>Thông điệp hiển thị.</returns>
    public static string OverdueMessage(int hours) => $"Ca đã mở quá {hours} giờ, hãy đóng ca.";

    /// <summary>Hàm làm gì: kiểm số tiền là số nguyên đồng từ 0 và tối đa 13 chữ số. Tham số: <paramref name="value"/> — giá trị nhập (null = thiếu). Trả về: <c>true</c> nếu hợp lệ. Tác dụng phụ: không.</summary>
    /// <param name="value">Số tiền.</param>
    /// <returns>Hợp lệ hay không.</returns>
    public static bool IsWholeMoney(decimal? value) => value is { } v && v >= 0 && v <= CashMax && v == decimal.Truncate(v);

    /// <summary>Hàm làm gì: bỏ khoảng trắng đầu / cuối; chuỗi toàn khoảng trắng coi là trống (R-10-01-22). Trả về: chuỗi sạch hoặc <c>null</c>. Tác dụng phụ: không.</summary>
    /// <param name="text">Chuỗi nhập.</param>
    /// <returns>Chuỗi đã cắt hoặc null khi trống.</returns>
    public static string? Clean(string? text)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    /// <summary>Hàm làm gì: số giờ tối đa hiện hành của ca (CF-45; trống / chưa có dòng = 24). Trả về: số giờ. Tác dụng phụ: không.</summary>
    /// <param name="setting">Dòng cấu hình (có thể null).</param>
    /// <returns>Số giờ tối đa.</returns>
    public static int MaxHours(ShiftSetting? setting) => setting?.MaxShiftHours ?? DefaultMaxShiftHours;

    /// <summary>Hàm làm gì: khách sạn đang dùng một két chung không (CF-44; chưa có dòng = <see cref="DefaultSharedCashDrawer"/>). Trả về: <c>true</c> nếu két chung. Tác dụng phụ: không.</summary>
    /// <param name="setting">Dòng cấu hình (có thể null).</param>
    /// <returns>Có dùng một két chung không.</returns>
    public static bool IsSharedDrawer(ShiftSetting? setting) => setting?.SharedCashDrawer ?? DefaultSharedCashDrawer;

    /// <summary>Hàm làm gì: ca chưa đóng mở quá <c>MaxShiftHours</c> giờ chưa (R-10-01-30). Trả về: <c>true</c> nếu quá giờ. Tác dụng phụ: không.</summary>
    /// <param name="openedAt">Giờ mở ca.</param>
    /// <param name="now">Giờ hiện tại.</param>
    /// <param name="maxHours">Số giờ tối đa.</param>
    /// <returns>Quá giờ hay không.</returns>
    public static bool IsOverdue(DateTime openedAt, DateTime now, int maxHours) => now - openedAt > TimeSpan.FromHours(maxHours);

    /// <summary>Hàm làm gì: có cần người thứ hai duyệt không — |chênh lệch| LỚN HƠN ngưỡng (bằng thì đóng ngay; ngưỡng trống thì không bao giờ cần — R-10-02-2). Trả về: <c>true</c> nếu cần duyệt. Tác dụng phụ: không.</summary>
    /// <param name="difference">Chênh lệch có dấu.</param>
    /// <param name="threshold">Ngưỡng CF-05 (null = không đặt).</param>
    /// <returns>Cần duyệt hay không.</returns>
    public static bool NeedsApproval(decimal difference, decimal? threshold) => threshold is { } t && Math.Abs(difference) > t;

    /// <summary>Hàm làm gì: tiền kỳ vọng = tiền đầu ca + thu − chi − nộp két − chi tiền mặt (R-10-02-16; có thể âm). Trả về: số kỳ vọng. Tác dụng phụ: không.</summary>
    /// <param name="opening">Tiền đầu ca.</param>
    /// <param name="cashIn">Tổng thu tiền mặt.</param>
    /// <param name="cashOut">Tổng chi tiền mặt.</param>
    /// <param name="drop">Tổng nộp két.</param>
    /// <param name="payout">Tổng chi tiền mặt khoản.</param>
    /// <returns>Tiền mặt kỳ vọng.</returns>
    public static decimal Expected(decimal opening, decimal cashIn, decimal cashOut, decimal drop, decimal payout) => opening + cashIn - cashOut - drop - payout;

    /// <summary>Hàm làm gì: định dạng số tiền VND nguyên có dấu phân cách hàng nghìn (R-10-05-32). Trả về: chuỗi. Tác dụng phụ: không.</summary>
    /// <param name="value">Số tiền.</param>
    /// <returns>Chuỗi đã định dạng.</returns>
    public static string FormatMoney(decimal value) => value.ToString("#,0", CultureInfo.InvariantCulture);

    /// <summary>Hàm làm gì: định dạng giờ trong thông điệp (<c>dd/MM/yyyy HH:mm</c>). Trả về: chuỗi. Tác dụng phụ: không.</summary>
    /// <param name="value">Thời điểm.</param>
    /// <returns>Chuỗi đã định dạng.</returns>
    public static string FormatTime(DateTime value) => value.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

    /// <summary>Hàm làm gì: «ngày hệ thống + giờ trong ngày» của một mốc ca (decisions #43): ngày lấy từ <paramref name="businessDate"/>, giờ lấy từ mốc thật; ca cũ chưa có ngày hệ thống ⇒ như <see cref="FormatTime"/>. Trả về: <c>dd/MM/yyyy HH:mm</c>. Tác dụng phụ: không.</summary>
    /// <param name="businessDate">Ngày hệ thống lúc xảy ra mốc (trống = chưa có).</param>
    /// <param name="real">Mốc thật.</param>
    /// <returns>Chuỗi đã định dạng.</returns>
    public static string FormatAt(DateTime? businessDate, DateTime real)
        => businessDate is { } day ? day.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) + " " + real.ToString("HH:mm", CultureInfo.InvariantCulture) : FormatTime(real);
}
