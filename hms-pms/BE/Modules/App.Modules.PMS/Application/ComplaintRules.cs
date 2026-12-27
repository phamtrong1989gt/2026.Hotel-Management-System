using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hằng số, thông điệp và hàm thuần của module Khiếu nại (MOD-13 · F-13-01…04, module #41). Thông điệp chép theo tệp chức năng (mục «Ngoại lệ & mã lỗi»); mã có hậu tố [AI đề xuất] ở tệp chức năng giữ nguyên tên.
/// </summary>
public static class ComplaintRules
{
    /// <summary>Chờ khoá quá hạn hoặc bế tắc ở lệnh của module này (giữ nguyên câu cũ; câu của Folio khác).</summary>
    public const string MsgErrSystemBusy = "Hệ thống đang đóng ngày, thử lại sau ít phút";
    /// <summary>Tên chức năng ghi vào <c>adm.Log.ObjectType</c> (A-67).</summary>
    public const string LogObject = "Complaint";

    /// <summary>Hằng che dữ liệu khi khách đã ẩn danh hoá (R-13-03-12) — dấu nhận biết ổn định.</summary>
    public const string Anonymized = "ĐÃ ẨN DANH";

    /// <summary>Độ dài tối đa mô tả / cách xử lý (R-13-01-11, R-13-03-9).</summary>
    public const int TextMaxLength = 2000;

    /// <summary>Độ dài tối đa lý do (mở lại, gắn, gỡ gắn — R-13-03-14, R-13-02-25 / 27).</summary>
    public const int ReasonMaxLength = 500;

    /// <summary>Độ dài tối đa chuỗi tìm nhanh (R-13-04-10).</summary>
    public const int KeywordMaxLength = 100;

    /// <summary>Số ký tự tối thiểu để tìm theo đơn / phòng (R-13-01-5, R-13-04-10).</summary>
    public const int KeywordMinLength = 2;

    /// <summary>Số đơn tối đa của ô tìm đơn (R-13-01-6).</summary>
    public const int MaxReservationOptions = 20;

    /// <summary>Số dòng tối đa mỗi nguồn khi tìm (DC-14).</summary>
    public const int SourcePageSize = 100;

    /// <summary>Số người dùng tối đa của ô chọn người phụ trách.</summary>
    public const int MaxUserOptions = 20;

    /// <summary>Trần số khiếu nại có đền bù phải đọc VW-05 cho bộ lọc Có / Đã huỷ (R-13-04-9).</summary>
    public const int CompensationFilterCap = 1000;

    /// <summary>Cỡ trang mặc định / tối đa (R-13-04-13: 10, 20, 50).</summary>
    public const int DefaultPageSize = 20;

    /// <summary>Cỡ trang tối đa.</summary>
    public const int MaxPageSize = 50;

    /// <summary>Cộng thêm vào CF-31 khi chờ khoá (cùng quy ước TX-05).</summary>
    public const int LockGraceSeconds = 5;

    /// <summary>Mã nguyên nhân ERR-STATE khi mốc so-sánh-rồi-ghi lệch.</summary>
    public const string ReasonStateChanged = "COMPLAINT_STATE_CHANGED";

    /// <summary>Mã từ chối / kết quả <c>HOTEL_MISMATCH</c>.</summary>
    public const string CodeHotelMismatch = "HOTEL_MISMATCH";
    /// <summary>Mã từ chối / kết quả <c>NOT_FOUND</c>.</summary>
    public const string CodeNotFound = "NOT_FOUND";
    /// <summary>Mã từ chối / kết quả <c>REQUIRED</c>.</summary>
    public const string CodeRequired = "REQUIRED";
    /// <summary>Mã từ chối / kết quả <c>SEVERITY_INVALID</c>.</summary>
    public const string CodeSeverityInvalid = "SEVERITY_INVALID";
    /// <summary>Mã từ chối / kết quả <c>NO_ACTIVE_CATEGORY</c>.</summary>
    public const string CodeNoActiveCategory = "NO_ACTIVE_CATEGORY";
    /// <summary>Mã từ chối / kết quả <c>CATEGORY_INACTIVE</c>.</summary>
    public const string CodeCategoryInactive = "CATEGORY_INACTIVE";
    /// <summary>Mã từ chối / kết quả <c>RESERVATION_ROOM_MISMATCH</c>.</summary>
    public const string CodeRoomMismatch = "RESERVATION_ROOM_MISMATCH";
    /// <summary>Mã từ chối / kết quả <c>COMPLAINT_DUPLICATE</c>.</summary>
    public const string CodeDuplicate = "COMPLAINT_DUPLICATE";
    /// <summary>Mã từ chối / kết quả <c>COMPLAINT_LINKED</c>.</summary>
    public const string CodeLinked = "COMPLAINT_LINKED";
    /// <summary>Mã từ chối / kết quả <c>ASSIGNEE_INVALID</c>.</summary>
    public const string CodeAssigneeInvalid = "ASSIGNEE_INVALID";
    /// <summary>Mã từ chối / kết quả <c>ASSIGNEE_REQUIRED</c>.</summary>
    public const string CodeAssigneeRequired = "ASSIGNEE_REQUIRED";
    /// <summary>Mã từ chối / kết quả <c>NOT_ASSIGNED</c>.</summary>
    public const string CodeNotAssigned = "NOT_ASSIGNED";
    /// <summary>Mã từ chối / kết quả <c>COMPLAINT_CLOSED</c>.</summary>
    public const string CodeClosed = "COMPLAINT_CLOSED";
    /// <summary>Mã từ chối / kết quả <c>COMPENSATION_EXISTS</c>.</summary>
    public const string CodeCompensationExists = "COMPENSATION_EXISTS";
    /// <summary>Mã từ chối / kết quả <c>REFUND_EXISTS</c>.</summary>
    public const string CodeRefundExists = "REFUND_EXISTS";
    /// <summary>Mã từ chối / kết quả <c>NOT_LINKED</c>.</summary>
    public const string CodeNotLinked = "NOT_LINKED";
    /// <summary>Mã từ chối / kết quả <c>TRANSACTION_NOT_ELIGIBLE</c>.</summary>
    public const string CodeNotEligible = "TRANSACTION_NOT_ELIGIBLE";
    /// <summary>Mã từ chối / kết quả <c>TRANSACTION_ALREADY_LINKED</c>.</summary>
    public const string CodeAlreadyLinked = "TRANSACTION_ALREADY_LINKED";
    /// <summary>Mã từ chối / kết quả <c>RESERVATION_STATE_UNKNOWN</c>.</summary>
    public const string CodeStateUnknown = "RESERVATION_STATE_UNKNOWN";
    /// <summary>Mã từ chối / kết quả <c>RESERVATION_ENDED</c>.</summary>
    public const string CodeReservationEnded = "RESERVATION_ENDED";
    /// <summary>Mã từ chối / kết quả <c>COMPENSATION_NOT_CONFIGURED</c>.</summary>
    public const string CodeNotConfigured = "COMPENSATION_NOT_CONFIGURED";
    /// <summary>Mã từ chối / kết quả <c>ERR-BUSY</c>.</summary>
    public const string CodeErrBusy = "ERR-BUSY";
    /// <summary>Mã từ chối / kết quả <c>COMPENSATION_FILTER_TOO_WIDE</c>.</summary>
    public const string CodeFilterTooWide = "COMPENSATION_FILTER_TOO_WIDE";

    /// <summary>Thông điệp: «Dữ liệu không tồn tại».</summary>
    public const string MsgNotFound = "Dữ liệu không tồn tại";
    /// <summary>Thông điệp: «Không tìm thấy đơn trong khách sạn này».</summary>
    public const string MsgReservationNotFound = "Không tìm thấy đơn trong khách sạn này";
    /// <summary>Thông điệp: «Khiếu nại đã thay đổi so với lúc bạn mở, vui lòng tải lại rồi làm lại.».</summary>
    public const string MsgStateChanged = "Khiếu nại đã thay đổi so với lúc bạn mở, vui lòng tải lại rồi làm lại.";
    /// <summary>Thông điệp: «Thông tin bắt buộc chưa nhập».</summary>
    public const string MsgRequired = "Thông tin bắt buộc chưa nhập";
    /// <summary>Thông điệp: «Bạn chưa nhập mô tả khiếu nại».</summary>
    public const string MsgDescriptionRequired = "Bạn chưa nhập mô tả khiếu nại";
    /// <summary>Thông điệp: «Mô tả không quá 2000 ký tự».</summary>
    public const string MsgDescriptionTooLong = "Mô tả không quá 2000 ký tự";
    /// <summary>Thông điệp: «Mức độ không hợp lệ».</summary>
    public const string MsgSeverityInvalid = "Mức độ không hợp lệ";
    /// <summary>Thông điệp: «Loại khiếu nại không còn được sử dụng».</summary>
    public const string MsgCategoryInactive = "Loại khiếu nại không còn được sử dụng";
    /// <summary>Thông điệp: «Chưa có loại khiếu nại đang sử dụng, hãy thêm loại ở danh mục Loại khiếu nại trước».</summary>
    public const string MsgNoActiveCategory = "Chưa có loại khiếu nại đang sử dụng, hãy thêm loại ở danh mục Loại khiếu nại trước";
    /// <summary>Thông điệp: «Phòng liên quan không thuộc đơn đã chọn».</summary>
    public const string MsgRoomMismatch = "Phòng liên quan không thuộc đơn đã chọn";
    /// <summary>Thông điệp: «Khiếu nại đã gắn giao dịch đền bù hoặc hoàn tiền, gỡ gắn trước khi đổi đơn».</summary>
    public const string MsgLinked = "Khiếu nại đã gắn giao dịch đền bù hoặc hoàn tiền, gỡ gắn trước khi đổi đơn";
    /// <summary>Thông điệp: «Người phụ trách không hợp lệ».</summary>
    public const string MsgAssigneeInvalid = "Người phụ trách không hợp lệ";
    /// <summary>Thông điệp: «Khiếu nại đang xử lý phải có người phụ trách».</summary>
    public const string MsgAssigneeRequired = "Khiếu nại đang xử lý phải có người phụ trách";
    /// <summary>Thông điệp: «Chưa có người phụ trách, hãy phân công trước».</summary>
    public const string MsgNotAssigned = "Chưa có người phụ trách, hãy phân công trước";
    /// <summary>Thông điệp: «Bạn chưa nhập cách xử lý».</summary>
    public const string MsgResolvedNoteRequired = "Bạn chưa nhập cách xử lý";
    /// <summary>Thông điệp: «Cách xử lý không quá 2000 ký tự».</summary>
    public const string MsgResolvedNoteTooLong = "Cách xử lý không quá 2000 ký tự";
    /// <summary>Thông điệp: «Bạn chưa nhập lý do mở lại».</summary>
    public const string MsgReopenReasonRequired = "Bạn chưa nhập lý do mở lại";
    /// <summary>Thông điệp: «Lý do mở lại không quá 500 ký tự».</summary>
    public const string MsgReopenReasonTooLong = "Lý do mở lại không quá 500 ký tự";
    /// <summary>Thông điệp: «Khiếu nại này đã có giao dịch đền bù».</summary>
    public const string MsgCompensationExists = "Khiếu nại này đã có giao dịch đền bù";
    /// <summary>Thông điệp: «Khiếu nại này đã có giao dịch hoàn tiền».</summary>
    public const string MsgRefundExists = "Khiếu nại này đã có giao dịch hoàn tiền";
    /// <summary>Thông điệp: «Khiếu nại này chưa gắn đền bù».</summary>
    public const string MsgCompensationNotLinked = "Khiếu nại này chưa gắn đền bù";
    /// <summary>Thông điệp: «Khiếu nại này chưa gắn hoàn tiền».</summary>
    public const string MsgRefundNotLinked = "Khiếu nại này chưa gắn hoàn tiền";
    /// <summary>Thông điệp: «Giao dịch không đủ điều kiện để gắn vào khiếu nại này».</summary>
    public const string MsgCompensationNotEligible = "Giao dịch không đủ điều kiện để gắn vào khiếu nại này";
    /// <summary>Thông điệp: «Giao dịch hoàn tiền không đủ điều kiện để gắn vào khiếu nại này».</summary>
    public const string MsgRefundNotEligible = "Giao dịch hoàn tiền không đủ điều kiện để gắn vào khiếu nại này";
    /// <summary>Thông điệp: «Giao dịch đền bù này đã gắn cho khiếu nại khác».</summary>
    public const string MsgCompensationAlreadyLinked = "Giao dịch đền bù này đã gắn cho khiếu nại khác";
    /// <summary>Thông điệp: «Giao dịch hoàn tiền này đã gắn cho khiếu nại khác».</summary>
    public const string MsgRefundAlreadyLinked = "Giao dịch hoàn tiền này đã gắn cho khiếu nại khác";
    /// <summary>Thông điệp: «Bạn chưa nhập lý do gỡ gắn».</summary>
    public const string MsgUnlinkReasonRequired = "Bạn chưa nhập lý do gỡ gắn";
    /// <summary>Thông điệp: «Lý do gỡ gắn không quá 500 ký tự».</summary>
    public const string MsgUnlinkReasonTooLong = "Lý do gỡ gắn không quá 500 ký tự";
    /// <summary>Thông điệp: «Lý do gắn không quá 500 ký tự».</summary>
    public const string MsgLinkReasonTooLong = "Lý do gắn không quá 500 ký tự";
    /// <summary>Thông điệp: «Không xác định được trạng thái của đơn, không ghi được đền bù».</summary>
    public const string MsgStateUnknown = "Không xác định được trạng thái của đơn, không ghi được đền bù";
    /// <summary>Thông điệp: «Đơn không còn phòng đang giữ chỗ hoặc đang ở, không ghi được đền bù; hoàn tiền sau Check-out ghi bằng điều chỉnh ở chức năng giao dịch rồi gắn vào khiếu nại».</summary>
    public const string MsgReservationEnded = "Đơn không còn phòng đang giữ chỗ hoặc đang ở, không ghi được đền bù; hoàn tiền sau Check-out ghi bằng điều chỉnh ở chức năng giao dịch rồi gắn vào khiếu nại";
    /// <summary>Thông điệp: «Khách sạn chưa cấu hình dịch vụ đền bù».</summary>
    public const string MsgNotConfigured = "Khách sạn chưa cấu hình dịch vụ đền bù";
    /// <summary>Thông điệp: «Bill này không còn nợ, không ghi được đền bù».</summary>
    public const string MsgBillNotOwing = "Bill này không còn nợ, không ghi được đền bù";
    /// <summary>Thông điệp: «Đến ngày phải không nhỏ hơn Từ ngày».</summary>
    public const string MsgDateRange = "Đến ngày phải không nhỏ hơn Từ ngày";
    /// <summary>Thông điệp: «Chuỗi tìm không quá 100 ký tự».</summary>
    public const string MsgKeywordTooLong = "Chuỗi tìm không quá 100 ký tự";
    /// <summary>Thông điệp: «Có hơn 1.000 khiếu nại có đền bù, hãy chọn khoảng ngày hẹp hơn hoặc thêm bộ lọc».</summary>
    public const string MsgFilterTooWide = "Có hơn 1.000 khiếu nại có đền bù, hãy chọn khoảng ngày hẹp hơn hoặc thêm bộ lọc";
    /// <summary>Thông điệp: «Giá trị lọc không hợp lệ».</summary>
    public const string MsgFilterInvalid = "Giá trị lọc không hợp lệ";
    /// <summary>Thông điệp: «Khiếu nại đang được xử lý ở phiên khác, thử lại sau».</summary>
    public const string MsgErrBusy = "Khiếu nại đang được xử lý ở phiên khác, thử lại sau";
    /// <summary>Thông điệp: «Bạn chưa chọn đơn đặt phòng».</summary>
    public const string MsgReservationRequired = "Bạn chưa chọn đơn đặt phòng";
    /// <summary>Thông điệp: «Bạn chưa chọn loại khiếu nại».</summary>
    public const string MsgCategoryRequired = "Bạn chưa chọn loại khiếu nại";

    /// <summary>Số phòng tối đa viết ra trong nhãn của một đơn (còn lại gộp thành «+N»).</summary>
    public const int LabelRoomLimit = 4;

    /// <summary>
    /// Hàm làm gì: nhãn của một đơn ở ô «Phòng / đơn» — phòng · mã đặt phòng · khách · trạng thái đơn (R-13-01-6). Phòng: các phòng đang ở; không có thì các phòng chưa huỷ, chưa
    /// no-show; chưa xếp phòng ⇒ «—»; phòng khớp <paramref name="keyword"/> đứng trước; quá <see cref="LabelRoomLimit"/> phòng ⇒ «+N». Khách: tên đặt phòng với đơn đoàn, còn lại
    /// họ tên người đặt. Tham số: <paramref name="reservation"/>; <paramref name="rooms"/> — (trạng thái, số phòng) của các phòng-đơn; <paramref name="keyword"/>.
    /// Trả về: nhãn. Tác dụng phụ: không.
    /// </summary>
    /// <param name="reservation">Đơn.</param>
    /// <param name="rooms">Phòng-đơn của đơn.</param>
    /// <param name="keyword">Chuỗi đang tìm hoặc null.</param>
    /// <returns>Nhãn một dòng.</returns>
    public static string ReservationLabel(Reservation reservation, IEnumerable<(EReservationRoomStatus Status, string? Code)> rooms, string? keyword)
    {
        var all = rooms.ToList();
        var staying = all.Where(x => x.Status == EReservationRoomStatus.Checkin).ToList();
        var shown = staying.Count > 0 ? staying : all.Where(x => x.Status is not (EReservationRoomStatus.Cancel or EReservationRoomStatus.NoShow)).ToList();
        var codes = shown.Where(x => x.Code != null).Select(x => x.Code!).Distinct()
            .OrderByDescending(x => keyword is not null && x.Contains(keyword, StringComparison.OrdinalIgnoreCase)).ThenBy(x => x, StringComparer.Ordinal).ToList();
        var room = codes.Count == 0 ? "—" : string.Join(", ", codes.Take(LabelRoomLimit)) + (codes.Count > LabelRoomLimit ? $" +{codes.Count - LabelRoomLimit}" : string.Empty);
        var guest = reservation.IsVisitors && !string.IsNullOrWhiteSpace(reservation.BookingName) ? reservation.BookingName : reservation.OrdererFullName;
        return string.Join(" · ", new[] { room, reservation.BookingReference, guest, reservation.Status.ToDisplayName() }.Where(x => !string.IsNullOrWhiteSpace(x)));
    }

    /// <summary>Hàm làm gì: lời nhắc trùng (R-13-01-15). Tham số: <paramref name="complaintId"/> — mã khiếu nại nhỏ nhất cùng loại chưa xử lý xong. Trả về: câu cảnh báo. Tác dụng phụ: không.</summary>
    /// <param name="complaintId">Mã khiếu nại trùng.</param>
    /// <returns>Câu cảnh báo.</returns>
    public static string DuplicateMessage(int complaintId) => $"Đơn này đã có khiếu nại cùng loại chưa xử lý xong: mã {complaintId}";

    /// <summary>Hàm làm gì: khiếu nại Resolved bị chặn cho thao tác <paramref name="action"/> (R-13-02-3 / 22 / 26, R-13-03-22 / 26). Tham số: <paramref name="action"/> — cụm động từ («ghi đền bù», «gắn hoàn tiền»…). Trả về: câu chặn. Tác dụng phụ: không.</summary>
    /// <param name="action">Thao tác bị chặn.</param>
    /// <returns>Câu chặn.</returns>
    public static string ClosedMessage(string action) => $"Khiếu nại đã xử lý xong, hãy mở lại khiếu nại trước khi {action}";

    /// <summary>Hàm làm gì: trạng thái thuộc nhóm «Chưa xử lý xong» (Open, InProgress — SM-08, CR-11: giá trị chưa khai nhóm ⇒ false). Tham số: <paramref name="status"/>. Trả về: true / false. Tác dụng phụ: không.</summary>
    /// <param name="status">Trạng thái.</param>
    /// <returns>Thuộc nhóm Chưa xử lý xong.</returns>
    public static bool IsUnresolved(EComplaintStatus status) => status is EComplaintStatus.Open or EComplaintStatus.InProgress;

    /// <summary>Hàm làm gì: trạng thái phòng-đơn thuộc nhóm đã khai của SM-01 (Giữ chỗ, Đang ở, Cuối) — gặp giá trị lạ ⇒ false (từ chối an toàn, R-13-01-4, R-13-02-5). Tham số: <paramref name="status"/>. Trả về: true / false. Tác dụng phụ: không.</summary>
    /// <param name="status">Trạng thái phòng-đơn.</param>
    /// <returns>Đã khai nhóm.</returns>
    public static bool IsKnownRoomStatus(EReservationRoomStatus status) => Enum.IsDefined(status);

    /// <summary>Hàm làm gì: bỏ khoảng trắng đầu / cuối; chuỗi rỗng hoặc chỉ khoảng trắng ⇒ null. Tham số: <paramref name="text"/>. Trả về: chuỗi đã cắt hoặc null. Tác dụng phụ: không.</summary>
    /// <param name="text">Chuỗi nhập.</param>
    /// <returns>Chuỗi đã cắt.</returns>
    public static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    /// <summary>Hàm làm gì: mốc so-sánh-rồi-ghi của khiếu nại = <c>UpdatedDate</c>, hoặc <c>CreatedDate</c> khi chưa sửa lần nào (R-13-01-19). Tham số: <paramref name="complaint"/>. Trả về: mốc. Tác dụng phụ: không.</summary>
    /// <param name="complaint">Khiếu nại.</param>
    /// <returns>Mốc thời điểm.</returns>
    public static DateTime Stamp(Complaint complaint) => complaint.UpdatedDate ?? complaint.CreatedDate;

    /// <summary>Hàm làm gì: chuỗi giá trị cho nhật ký «trường: cũ → mới» — null ⇒ «trống». Tham số: <paramref name="value"/>. Trả về: chuỗi. Tác dụng phụ: không.</summary>
    /// <param name="value">Giá trị.</param>
    /// <returns>Chuỗi hiển thị.</returns>
    public static string LogValue(object? value) => value switch
    {
        null => "trống",
        Enum e => Convert.ToInt32(e).ToString(System.Globalization.CultureInfo.InvariantCulture),
        _ => Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "trống",
    };
}
