using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật thuần của khung lô MOD-06 ĐỢT 4 (A-137; F-06-11, F-06-12, F-06-13): mã loại thao tác (R-06-11-38), mã kết quả dòng, thông điệp, mã chống lặp con xác định
/// (dòng: (BatchId, ItemNo) — R-06-11-25; phí huỷ: (BatchId, phòng-đơn, FEE) — R-06-11-16 / OQ-M06-072), tính trạng thái cuối (R-06-11-28), đọc ô của tệp nhập (R-06-13-6).
/// </summary>
public static class ReservationBatchRules
{
    /// <summary>Tiền tố mã loại của MOD-06 (EP-16: danh sách MỞ; lô buồng phòng / ẩn danh khách KHÔNG mang tiền tố này).</summary>
    public const string TypePrefix = "M06-BATCH_";

    /// <summary>Dòng đã ở đúng trạng thái đích lúc xem trước (Bỏ qua — R-06-11-27).</summary>
    public const string CodeAlreadyDone = "DA_DUNG_TRANG_THAI";

    /// <summary>Dòng giữ chờ quyết định của lô nhập (Result 2 + HOLD — R-06-11-28, R-06-13-15).</summary>
    public const string CodeHold = "HOLD";

    /// <summary>Cảnh báo mới chưa xác nhận lúc chạy (R-06-11-31).</summary>
    public const string CodeReconfirm = "CAN_XAC_NHAN_LAI";

    /// <summary>Lỗi không lường trước của một dòng (giao dịch dòng đã lùi).</summary>
    public const string CodeRowError = "LOI_DONG";

    /// <summary>Tệp tạm đã hết hạn / đã xoá khi Thử lại (R-06-13-25).</summary>
    public const string CodeFileGone = "TEP_DA_XOA";

    /// <summary>Người gọi không có quyền của lệnh đơn lẻ gốc (R-06-11-6).</summary>
    public const string CodeForbidden = "KHONG_CO_QUYEN";

    /// <summary>Chọn trùng một phòng cho hai dòng gợi ý (F-06-12).</summary>
    public const string CodeRoomDuplicate = "ROOM_DUPLICATE";

    /// <summary>NoShow khi chưa tới ngày nhận (R-06-11-14).</summary>
    public const string CodeNotArrived = "CHUA_DEN_NGAY";

    /// <summary>Check-out bị Folio chặn (GATE-03: bill còn số dư, tiền phòng chưa ghi) — Xem trước nêu ngay, không đợi lúc chạy.</summary>
    public const string CodeFolioBlocked = "FOLIO_CHUA_TAT_TOAN";

    /// <summary>Chỉ bị chặn vì lô làm đơn HẾT phòng mở mà bill khác (Folio chung…) còn số dư (R-08-09-35): giữ lại một phòng thì phòng này trả được — giao diện vẫn cho chọn.</summary>
    public const string CodeFolioLastRoom = "FOLIO_CHUNG_CHUA_TAT_TOAN";

    /// <summary>Đơn tạm giữ của người khác (R-06-11-14).</summary>
    public const string CodeHoldOwner = "CHI_NGUOI_TAO_HUY";

    /// <summary>Ngày trả mới không hợp lệ (R-06-11-21).</summary>
    public const string CodeBadCheckOut = "NGAY_TRA_SAI";

    /// <summary>Rút ngày trả / rời sớm mà không có mã ShortenStay (R-06-11-11).</summary>
    public const string CodeShortenForbidden = "SHORTEN_FORBIDDEN";

    /// <summary>Lỗi ô của CMD-04 (MOD-03 không trả mã — giữ thông điệp của MOD-03 ở kết quả lần chạy).</summary>
    public const string CodeCustomerInput = "LOI_HO_SO_KHACH";

    /// <summary>Xác nhận cảnh báo còn thiếu (lệnh Chạy / Thử lại).</summary>
    public const string CodeConfirmRequired = "CONFIRM_REQUIRED";

    /// <summary>Mọi dòng bị Chặn (R-06-11-23).</summary>
    public const string CodeAllBlocked = "ALL_BLOCKED";

    /// <summary>Thiếu chính sách trùng (F-06-13).</summary>
    public const string CodePolicyRequired = "POLICY_REQUIRED";

    /// <summary>Tệp sai mẫu (R-06-13-4).</summary>
    public const string CodeFileInvalid = "IMPORT_FILE_INVALID";

    /// <summary>Lý do bắt buộc trống.</summary>
    public const string CodeReasonRequired = "REASON_REQUIRED";

    /// <summary>Mã nhập: phòng-đơn không xác định (R-06-13-5).</summary>
    public const string CodeRoomUnresolved = "PHONG_KHONG_XAC_DINH";

    /// <summary>Mã nhập: phòng-đơn nhóm Cuối (R-06-13-3).</summary>
    public const string CodeRoomClosed = "PHONG_DON_KHONG_HOP_LE";

    /// <summary>Mã nhập: thiếu họ tên.</summary>
    public const string CodeNameMissing = "THIEU_HO_TEN";

    /// <summary>Mã nhập: giới tính sai.</summary>
    public const string CodeSexInvalid = "SAI_GIOI_TINH";

    /// <summary>Mã nhập: quốc tịch sai.</summary>
    public const string CodeNationalityInvalid = "SAI_QUOC_TICH";

    /// <summary>Mã nhập: ngày sinh sai.</summary>
    public const string CodeBirthdayInvalid = "SAI_NGAY_SINH";

    /// <summary>Mã nhập: giờ vào sai / ngoài cận (R-06-13-12).</summary>
    public const string CodeTimeInvalid = "SAI_GIO_VAO";

    /// <summary>Mã nhập: có số giấy tờ mà thiếu / sai loại (R-06-13-11).</summary>
    public const string CodeIdTypeMissing = "THIEU_LOAI_GIAY_TO";

    /// <summary>Cảnh báo nhập: trùng hồ sơ có sẵn (CMD-04 Existing / Duplicate).</summary>
    public const string CodeDuplicateProfile = "TRUNG_HO_SO";

    /// <summary>Cảnh báo nhập: trùng trong chính tệp (R-06-13-8).</summary>
    public const string CodeDuplicateInFile = "TRUNG_TRONG_FILE";

    /// <summary>Khách đã ở chính phòng-đơn (Bỏ qua — R-06-13-13).</summary>
    public const string CodeAlreadyInRoom = "ALREADY_IN_ROOM";

    /// <summary>Mã nhập: số giấy tờ ở dạng số mũ của Excel (vd «1.09E+11» — đã mất chữ số) [AI-PROPOSED review R3 major 3, A-146].</summary>
    public const string CodeIdNumberInvalid = "SAI_SO_GIAY_TO";

    /// <summary>Mã từ chối tải lên: kho tệp tạm của khách sạn đã đủ trần tệp còn hạn (review R3 minor, A-146).</summary>
    public const string CodeStoreFull = "KHO_TEP_DAY";

    /// <summary>Lý do / thông điệp tối đa 500 ký tự.</summary>
    public const int ReasonMaxLength = 500;

    /// <summary>Phí huỷ tối đa (R-06-11-15).</summary>
    public const decimal FeeMax = 9_999_999_999_999m;

    /// <summary>Dòng dữ liệu tối đa của tệp nhập (R-06-13-4).</summary>
    public const int ImportMaxRows = 500;

    /// <summary>Dung lượng tối đa của tệp nhập (2 MB — R-06-13-4).</summary>
    public const int ImportMaxBytes = 2 * 1024 * 1024;

    /// <summary>Số dòng mỗi trang xem trước / kết quả nhập (R-06-13-29).</summary>
    public const int ImportPageSize = 100;

    /// <summary>Trần cứng số dòng của bảng «Thêm nhiều phòng» sau khi trải số lượng (A-131 mục 2; ≤ CF-10 tối đa 500).</summary>
    public const int AddRoomsHardCap = 500;

    /// <summary>Tên cột cố định của tệp nhập, ĐÚNG thứ tự (R-06-13-4).</summary>
    public static readonly string[] ImportHeaders = ["Mã phòng", "Thứ tự phòng-đơn", "Họ tên", "Giới tính", "Quốc tịch", "Số giấy tờ", "Loại giấy tờ", "Ngày sinh", "Giờ vào"];

    public const string MsgLimit = "Vượt giới hạn: một đơn tối đa {0} phòng-đơn, một lô tối đa {0} dòng. Giảm số lượng hoặc liên hệ quản lý để đổi giới hạn.";
    public const string MsgNotFound = "Dữ liệu không tồn tại";
    public const string MsgReadOnlyOrder = "Đơn không còn ở trạng thái Đã đặt hoặc Đã Check-in nên không chạy được thao tác hàng loạt";
    public const string MsgReasonRequired = "Lý do không được để trống";
    public const string MsgConfirmRequired = "Hãy xác nhận đã đọc các cảnh báo trước khi chạy";
    public const string MsgAllBlocked = "Mọi dòng đều bị chặn — không có dòng nào chạy được";
    public const string MsgReconfirm = "Cần xác nhận lại";
    public const string MsgRowError = "Dòng gặp lỗi khi ghi; đã lùi lại, Thử lại được";
    public const string MsgForbidden = "Bạn không có quyền {0} nên không chạy được lô này";
    public const string MsgSelectRows = "Chọn ít nhất một phòng-đơn";
    public const string MsgRequestReused = "Mã yêu cầu đã dùng cho một thao tác khác. Tải lại rồi làm lại.";
    public const string MsgNotRetryable = "Lô không có dòng Lỗi để thử lại";
    public const string MsgNotResumable = "Lô không ở trạng thái Dừng do đổi ngày";
    public const string MsgRetryStopped = "Lô đang Dừng do đổi ngày — bấm Tiếp tục để chạy các dòng chưa xử lý trước, rồi mới Thử lại dòng Lỗi";
    public const string MsgFeeDuplicate = "Phí huỷ của phòng-đơn {0} khai hai lần — mỗi phòng-đơn một dòng phí";
    public const string MsgFeeOutside = "Phí huỷ khai cho phòng-đơn {0} không nằm trong các dòng đã chọn";
    public const string MsgAssignmentDuplicate = "Phòng-đơn {0} được gán hai phòng trong gợi ý — mỗi phòng-đơn một phòng";
    public const string MsgStoreFull = "Đang có quá nhiều file nhập chờ xử lý ở khách sạn này. Áp dụng hoặc chờ file cũ hết hạn rồi tải lên lại.";
    public const string MsgIdNumberExponent = "Số giấy tờ ở dạng số mũ (vd 1.09E+11) nên đã mất chữ số — định dạng cột Số giấy tờ là Văn bản (Text) rồi nhập lại";
    public const string MsgDayChanged = "Ngày hệ thống đã đổi từ {0} sang {1}. Tải lại màn hình rồi làm lại.";
    public const string MsgDuplicateRoom = "Phòng {0} đã chọn cho phòng-đơn khác trong gợi ý";
    public const string MsgBadCheckOut = "Ngày trả mới không hợp lệ cho phòng-đơn này";
    public const string MsgReasonNeeded = "Rời sớm / rút ngắn ngày trả — cần MỘT lý do chung cho cả lô";
    public const string MsgFeeForbidden = "Bạn không có quyền ghi phí huỷ — bỏ phí của các dòng hoặc nhờ người có quyền";
    public const string MsgShortenForbidden = "Bạn không có quyền rút ngày trả — sửa ngày trả bằng màn sửa phòng-đơn";
    public const string MsgCheckOutBeforeIn = "Giờ rời thực chung sớm hơn giờ vào thực của phòng-đơn";

    /// <summary>
    /// Ghi chú dòng lô Check-out (decisions #106 mục 2 — phương án a): phòng-đơn đã có tiền giờ / phụ phí (ROOM_HOUR · EAL_IN · EAL_OUT) KHÔNG nhận giờ chung — dùng giờ ra đã tính tiền
    /// (lệnh đơn R-06-07-6); <paramref name="at"/> = giờ mặc định của hộp Check-out đơn (ChargedToTime, chưa có ⇒ ngày hệ thống + giờ hiện tại).
    /// </summary>
    /// <param name="at">Giờ ra sẽ ghi.</param>
    /// <returns>Câu ghi chú.</returns>
    public static string MsgChargedTimeUsed(DateTime at)
        => $"Phòng đã có tiền giờ / phụ phí về muộn: dùng giờ trả đã tính tiền ({at.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)}), không áp giờ rời chung";
    public const string MsgCheckOutFuture = "Giờ rời thực không được sau thời điểm hiện tại";
    public const string MsgFee = "Phí huỷ phải là số nguyên đồng từ 0 đến 9.999.999.999.999";
    public const string MsgNoCancelFeeBinding = "Chưa gán dịch vụ phí huỷ, chỉ huỷ được khi mọi bill bằng 0";
    public const string MsgHoldNoFee = "Đơn tạm giữ không ghi phí huỷ";
    public const string MsgNotArrived = "Chưa đến ngày nhận phòng";
    public const string MsgHoldOwner = "Đơn tạm giữ chỉ người tạo hoặc quản trị viên huỷ";
    public const string MsgQuantity = "Số lượng từ 1 đến {0} phòng";
    public const string MsgGuests = "Số khách từ 0 đến 100";
    public const string MsgCheckInPast = "Ngày nhận không được nhỏ hơn ngày hệ thống {0}";
    public const string MsgCheckOutAfterIn = "Ngày trả phải sau ngày nhận";
    public const string MsgRoomTypeRequired = "Loại phòng không được để trống";
    public const string MsgPolicyRequired = "Chọn chính sách xử lý khách trùng";
    public const string MsgFileInvalid = "File không đúng mẫu: {0}";
    public const string MsgFileGone = "File nhập đã hết hạn lưu. Hãy tải file lên lại để nhập tiếp.";
    public const string MsgHoldGone = "Dòng {0} giữ chờ quyết định; file nhập đã hết hạn lưu nên không còn nội dung dòng";
    public const string MsgRoomUnresolved = "Không xác định được phòng-đơn của dòng (điền đúng MỘT trong hai cột Mã phòng / Thứ tự phòng-đơn)";
    public const string MsgRoomClosed = "Phòng-đơn đã Check-out, Huỷ hoặc NoShow";
    public const string MsgNameMissing = "Thiếu họ tên";
    public const string MsgSexInvalid = "Giới tính không hợp lệ (Nam / Nữ / Khác)";
    public const string MsgNationalityInvalid = "Quốc tịch không có trong danh mục";
    public const string MsgBirthdayInvalid = "Ngày sinh phải dạng dd/MM/yyyy và là ngày có thật";
    public const string MsgTimeFormat = "Giờ vào phải dạng dd/MM/yyyy HH:mm";
    public const string MsgTimeAfterNow = "Giờ vào không được sau giờ hiện tại";
    public const string MsgTimeAfterPlanned = "Giờ vào không được sau giờ trả dự kiến của phòng-đơn";
    public const string MsgTimeBeforeArrival = "Giờ vào không được trước ngày nhận phòng";
    public const string MsgIdTypeMissing = "Có số giấy tờ thì phải có loại giấy tờ hợp lệ";
    public const string MsgDuplicateProfile = "Trùng hồ sơ khách có sẵn của khách sạn";
    public const string MsgDuplicateInFile = "Trùng số giấy tờ và quốc tịch với dòng {0} của file";
    public const string MsgNoCandidate = "Đơn không có phòng-đơn Đã đặt nào chưa gán phòng";
    public const string MsgNoEmptyRooms = "Không còn phòng trống đúng loại và khoảng ngày";

    /// <summary>Hàm làm gì: mã loại lưu ở <c>OperationType</c> (R-06-11-38, ≤ 50 ký tự). Trả về: mã.</summary>
    /// <param name="type">Loại.</param>
    /// <returns>Mã loại.</returns>
    public static string TypeCode(EReservationBatchOperation type) => type switch
    {
        EReservationBatchOperation.CheckIn => TypePrefix + "CHECKIN",
        EReservationBatchOperation.CheckOut => TypePrefix + "CHECKOUT",
        EReservationBatchOperation.Cancel => TypePrefix + "CANCEL",
        EReservationBatchOperation.NoShow => TypePrefix + "NOSHOW",
        EReservationBatchOperation.AddRooms => TypePrefix + "ADD_ROOMS",
        EReservationBatchOperation.ChangeCheckOutDate => TypePrefix + "CHANGE_CHECKOUT_DATE",
        EReservationBatchOperation.AutoAssign => TypePrefix + "AUTO_ASSIGN",
        _ => TypePrefix + "IMPORT_GUESTS",
    };

    /// <summary>Hàm làm gì: đọc ngược mã loại. Trả về: loại, hoặc <c>null</c> khi không phải lô MOD-06 (lô buồng phòng / ẩn danh).</summary>
    /// <param name="code">Mã loại.</param>
    /// <returns>Loại hoặc null.</returns>
    public static EReservationBatchOperation? ParseType(string? code)
    {
        foreach (var type in Enum.GetValues<EReservationBatchOperation>())
            if (string.Equals(TypeCode(type), code, StringComparison.Ordinal))
                return type;
        return null;
    }

    /// <summary>Hàm làm gì: mã chống lặp của lệnh đơn lẻ mà dòng gọi — khoá con (BatchId, ItemNo), KHÔNG dùng mã phòng-đơn (R-06-11-25, R-06-13-22).</summary>
    /// <param name="batchId">Lô.</param>
    /// <param name="itemNo">Dòng.</param>
    /// <returns>Mã chống lặp.</returns>
    public static string RowRequestId(int batchId, int itemNo) => string.Create(CultureInfo.InvariantCulture, $"B{batchId}-{itemNo}");

    /// <summary>Hàm làm gì: mã chống lặp của lệnh ghi phí huỷ — XÁC ĐỊNH theo (BatchId, phòng-đơn, FEE) nên Thử lại / gửi lại KHÔNG ghi phí lần hai (R-06-11-16, OQ-M06-072).</summary>
    /// <param name="batchId">Lô.</param>
    /// <param name="reservationRoomId">Phòng-đơn.</param>
    /// <returns>Mã chống lặp.</returns>
    public static string FeeRequestId(int batchId, int reservationRoomId) => string.Create(CultureInfo.InvariantCulture, $"B{batchId}-{reservationRoomId}-FEE");

    /// <summary>Hàm làm gì: mã chống lặp CMD-04 của dòng nhập (Thử lại dùng lại ⇒ không tạo hồ sơ lần hai).</summary>
    /// <param name="batchId">Lô.</param>
    /// <param name="itemNo">Dòng.</param>
    /// <returns>Mã chống lặp.</returns>
    public static string CustomerRequestId(int batchId, int itemNo) => string.Create(CultureInfo.InvariantCulture, $"B{batchId}-{itemNo}-C");

    /// <summary>Hàm làm gì: mã chống lặp của lô con thứ <paramref name="k"/> (từ 1) của MỘT lần nhập — lô 1 mang đúng mã gốc, lô k &gt; 1 mang «gốc#k» (R-06-13-21).</summary>
    /// <param name="root">Mã gốc.</param>
    /// <param name="k">Thứ tự lô con.</param>
    /// <returns>Mã chống lặp.</returns>
    public static string SubRequestId(string root, int k) => k == 1 ? root : string.Create(CultureInfo.InvariantCulture, $"{root}#{k}");

    /// <summary>Hàm làm gì: cắt mã kết quả về 50 ký tự (cột <c>varchar(50)</c>).</summary>
    /// <param name="code">Mã.</param>
    /// <returns>Mã đã cắt.</returns>
    public static string? Code(string? code) => code is { Length: > 50 } ? code[..50] : code;

    /// <summary>Hàm làm gì: chuẩn hoá lý do (cắt khoảng trắng đầu cuối; trống ⇒ null — R-06-11-13).</summary>
    /// <param name="reason">Lý do.</param>
    /// <returns>Lý do chuẩn hoá.</returns>
    public static string? NormalizeReason(string? reason) => string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();

    /// <summary>Hàm làm gì: lý do chung của lô Huỷ / NoShow BẮT BUỘC khi lô ≥ 2 dòng hoặc có phòng-đơn đã từng hoàn tác Check-in (R-06-11-13).</summary>
    /// <param name="rows">Số dòng.</param>
    /// <param name="anyUndone">Có phòng-đơn <c>CheckInUndoCount</c> &gt; 0.</param>
    /// <returns>Bắt buộc hay không.</returns>
    public static bool CancelReasonRequired(int rows, bool anyUndone) => rows >= 2 || anyUndone;

    /// <summary>Hàm làm gì: phí huỷ hợp lệ (số nguyên đồng 0..9.999.999.999.999 — R-06-11-15).</summary>
    /// <param name="amount">Số tiền.</param>
    /// <returns>Hợp lệ.</returns>
    public static bool FeeValid(decimal amount) => amount >= 0 && amount <= FeeMax && decimal.Truncate(amount) == amount;

    /// <summary>
    /// Hàm làm gì: trạng thái cuối của lô từ các dòng (R-06-11-28): dừng do ngày, HOẶC còn dòng «Chưa xử lý (ERR-DAY)» (vd lô đóng lại sau một lượt chỉ chạy dòng khác) ⇒ Dừng do ERR-DAY
    /// — để «Tiếp tục» còn nhận lô, dòng ERR-DAY không kẹt vĩnh viễn (review R3 major 1, A-146); còn dòng Lỗi / Chưa xử lý khác ⇒ Hoàn tất có lỗi; ngược lại Hoàn tất (HOLD vẫn tính Hoàn tất).
    /// </summary>
    /// <param name="items">Các dòng.</param>
    /// <param name="dayStopped">Lô dừng vì ngày hệ thống đổi.</param>
    /// <returns>Trạng thái.</returns>
    public static EBatchStatus FinalStatus(IReadOnlyCollection<BatchOperationItem> items, bool dayStopped)
        => dayStopped || items.Any(x => x.Result == EBatchItemResult.NotProcessed && x.ResultCode == ReservationRules.CodeErrDay) ? EBatchStatus.StoppedByDayError
            : items.Any(x => x.Result is EBatchItemResult.Error or EBatchItemResult.NotProcessed) ? EBatchStatus.CompletedWithErrors : EBatchStatus.Completed;

    /// <summary>
    /// Hàm làm gì: kiểm tham số THEO PHÒNG-ĐƠN của lô (review R3 major 2, A-146): phí huỷ / phòng gợi ý khai hai lần cho cùng phòng-đơn, hoặc phí cho phòng-đơn ngoài các dòng đã chọn
    /// ⇒ câu từ chối cả lệnh (trước đây Xem trước lấy dòng ĐẦU, Chạy lấy dòng CUỐI ⇒ ghi phí / xếp phòng khác cái đã xem). Trả về: null khi hợp lệ.
    /// </summary>
    /// <param name="fees">Các dòng phí huỷ.</param>
    /// <param name="assignments">Các dòng phòng gợi ý.</param>
    /// <param name="selected">Phòng-đơn đã chọn (null = không kiểm «ngoài tập chọn» của phí).</param>
    /// <returns>Câu từ chối hoặc null.</returns>
    public static string? LineParametersError(IEnumerable<ReservationBatchFeeLine> fees, IEnumerable<ReservationBatchAssignLine> assignments, IReadOnlyCollection<int>? selected)
    {
        var feeList = fees.ToList();
        if (feeList.GroupBy(x => x.ReservationRoomId).FirstOrDefault(g => g.Count() > 1) is { } twice)
            return string.Format(CultureInfo.InvariantCulture, MsgFeeDuplicate, twice.Key);
        if (selected is not null && feeList.FirstOrDefault(x => !selected.Contains(x.ReservationRoomId)) is { } outside)
            return string.Format(CultureInfo.InvariantCulture, MsgFeeOutside, outside.ReservationRoomId);
        if (assignments.GroupBy(x => x.ReservationRoomId).FirstOrDefault(g => g.Count() > 1) is { } doubled)
            return string.Format(CultureInfo.InvariantCulture, MsgAssignmentDuplicate, doubled.Key);
        return null;
    }

    /// <summary>Hàm làm gì: từ điển phí huỷ theo phòng-đơn — DÙNG CHUNG cho Xem trước và Chạy (sau <see cref="LineParametersError"/> nên mỗi khoá một dòng). Trả về: phòng-đơn → phí.</summary>
    /// <param name="fees">Các dòng phí.</param>
    /// <returns>Từ điển.</returns>
    public static Dictionary<int, decimal> FeeMap(IEnumerable<ReservationBatchFeeLine> fees)
        => fees.GroupBy(x => x.ReservationRoomId).ToDictionary(g => g.Key, g => g.First().Amount);

    /// <summary>Hàm làm gì: từ điển phòng gợi ý theo phòng-đơn — DÙNG CHUNG cho Xem trước và Chạy. Trả về: phòng-đơn → phòng.</summary>
    /// <param name="assignments">Các dòng gợi ý.</param>
    /// <returns>Từ điển.</returns>
    public static Dictionary<int, int> AssignmentMap(IEnumerable<ReservationBatchAssignLine> assignments)
        => assignments.GroupBy(x => x.ReservationRoomId).ToDictionary(g => g.Key, g => g.First().RoomId);

    /// <summary>Hàm làm gì: số giấy tờ ở dạng số mũ của Excel («1.09E+11», «1,09E+11») — chữ số đã mất, không nhận (review R3 major 3, A-146).</summary>
    /// <param name="text">Ô.</param>
    /// <returns>Là dạng số mũ.</returns>
    public static bool IsExponentNumber(string? text)
        => !string.IsNullOrWhiteSpace(text) && System.Text.RegularExpressions.Regex.IsMatch(text.Trim(), @"^[+-]?\d+([.,]\d+)?[eE][+-]?\d+$");

    /// <summary>Hàm làm gì: dòng đã ở kết quả CUỐI (Đã xử lý, hoặc Bỏ qua không phải HOLD) — điều kiện xoá sớm tệp tạm (R-06-13-18).</summary>
    /// <param name="item">Dòng.</param>
    /// <returns>Cuối hay chưa.</returns>
    public static bool IsFinal(BatchOperationItem item)
        => item.Result == EBatchItemResult.Processed || (item.Result == EBatchItemResult.Skipped && item.ResultCode != CodeHold);

    /// <summary>Hàm làm gì: dòng còn chờ chạy (Chưa xử lý và chưa gắn mã như ERR-DAY).</summary>
    /// <param name="item">Dòng.</param>
    /// <returns>Còn chờ.</returns>
    public static bool IsPending(BatchOperationItem item) => item.Result == EBatchItemResult.NotProcessed && item.ResultCode == null;

    /// <summary>Hàm làm gì: dòng nhật ký của lô — loại, mã đơn, số dòng theo kết quả, lý do chung (≤ 500); KHÔNG dữ liệu cá nhân (R-06-11-35 / 36).</summary>
    /// <param name="action">Việc (tạo / kết thúc / thử lại / tiếp tục).</param>
    /// <param name="type">Mã loại.</param>
    /// <param name="bookingReference">Mã đặt phòng.</param>
    /// <param name="items">Các dòng.</param>
    /// <param name="reason">Lý do chung (có thể trống).</param>
    /// <returns>Câu nhật ký.</returns>
    public static string LogLine(string action, string type, string bookingReference, IReadOnlyCollection<BatchOperationItem> items, string? reason)
    {
        var processed = items.Count(x => x.Result == EBatchItemResult.Processed);
        var held = items.Count(x => x.Result == EBatchItemResult.Skipped && x.ResultCode == CodeHold);
        var skipped = items.Count(x => x.Result == EBatchItemResult.Skipped) - held;
        var errors = items.Count(x => x.Result == EBatchItemResult.Error);
        var pending = items.Count(x => x.Result == EBatchItemResult.NotProcessed);
        var text = string.Create(CultureInfo.InvariantCulture,
            $"{type} (lô) {action} — đơn {bookingReference}: {items.Count} dòng; đã xử lý {processed}, bỏ qua {skipped}, chờ quyết định {held}, lỗi {errors}, chưa xử lý {pending}");
        return reason is null ? text : $"{text}; lý do: {(reason.Length > ReasonMaxLength ? reason[..ReasonMaxLength] : reason)}";
    }

    /// <summary>Hàm làm gì: khoá tệp tạm hợp lệ «r{mã đơn}-{32 hex}.csv|.xlsx» (không đường dẫn) — mã đơn GẮN trong khoá để tệp của đơn A không áp được vào đơn B (review minor 9).</summary>
    /// <param name="fileKey">Khoá.</param>
    /// <returns>Hợp lệ.</returns>
    public static bool IsValidFileKey(string? fileKey)
        => !string.IsNullOrEmpty(fileKey) && fileKey.Length <= 64 && System.Text.RegularExpressions.Regex.IsMatch(fileKey, @"^r[0-9]{1,10}-[0-9a-f]{32}\.(csv|xlsx)$");

    /// <summary>Hàm làm gì: sinh khoá tệp tạm mới cho đơn. Trả về: khoá.</summary>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="extension">Đuôi (.csv / .xlsx).</param>
    /// <returns>Khoá tệp.</returns>
    public static string NewFileKey(int reservationId, string extension)
        => string.Create(CultureInfo.InvariantCulture, $"r{reservationId}-{Guid.NewGuid():N}{extension}");

    /// <summary>Hàm làm gì: khoá tệp thuộc đúng đơn (khoá hợp lệ + tiền tố mã đơn khớp).</summary>
    /// <param name="fileKey">Khoá.</param>
    /// <param name="reservationId">Đơn.</param>
    /// <returns>Thuộc đơn hay không.</returns>
    public static bool FileKeyBelongsTo(string? fileKey, int reservationId)
        => IsValidFileKey(fileKey) && fileKey!.StartsWith(FileKeyPrefix(reservationId), StringComparison.Ordinal);

    /// <summary>Hàm làm gì: tiền tố khoá tệp tạm của một đơn («r{mã đơn}-»).</summary>
    /// <param name="reservationId">Đơn.</param>
    /// <returns>Tiền tố.</returns>
    public static string FileKeyPrefix(int reservationId) => string.Create(CultureInfo.InvariantCulture, $"r{reservationId}-");

    /// <summary>Hàm làm gì: đọc ô Giới tính — mã (0 / 1 / 2), tên enum hoặc tên hiển thị (Nam / Nữ / Khác) (R-06-13-6).</summary>
    /// <param name="text">Ô.</param>
    /// <returns>Giới tính, hoặc null khi sai / trống.</returns>
    public static ESex? ParseSex(string? text)
    {
        var value = (text ?? string.Empty).Trim();
        if (value.Length == 0)
            return null;
        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var code))
            return code is 0 or 1 or 2 ? (ESex)code : null;
        if (Enum.TryParse<ESex>(value, ignoreCase: true, out var named) && Enum.IsDefined(named))
            return named;
        return value.ToLowerInvariant() switch
        {
            "nam" => ESex.Male,
            "nữ" or "nu" => ESex.Female,
            "khác" or "khac" => ESex.Other,
            _ => null,
        };
    }

    /// <summary>Hàm làm gì: đọc ô Loại giấy tờ — mã 0 / 1 / 2 / 3 / 9, tên enum hoặc tên hiển thị (R-06-13-6).</summary>
    /// <param name="text">Ô.</param>
    /// <returns>Loại, hoặc null khi sai / trống.</returns>
    public static EIdentificationType? ParseIdType(string? text)
    {
        var value = (text ?? string.Empty).Trim();
        if (value.Length == 0)
            return null;
        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var code))
            return code is 0 or 1 or 2 or 3 or 9 ? (EIdentificationType)code : null;
        if (Enum.TryParse<EIdentificationType>(value, ignoreCase: true, out var named) && Enum.IsDefined(named))
            return named;
        foreach (var type in Enum.GetValues<EIdentificationType>())
            if (string.Equals(type.ToDisplayName(), value, StringComparison.OrdinalIgnoreCase))
                return type;
        return null;
    }

    /// <summary>Hàm làm gì: đọc ngày dd/MM/yyyy (ngày có thật). Trả về: ngày hoặc null.</summary>
    /// <param name="text">Ô.</param>
    /// <returns>Ngày.</returns>
    public static DateTime? ParseDay(string? text)
        => DateTime.TryParseExact((text ?? string.Empty).Trim(), ["dd/MM/yyyy", "d/M/yyyy"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day.Date : null;

    /// <summary>Hàm làm gì: đọc giờ dd/MM/yyyy HH:mm (UTC+7). Trả về: thời điểm hoặc null.</summary>
    /// <param name="text">Ô.</param>
    /// <returns>Thời điểm.</returns>
    public static DateTime? ParseTime(string? text)
        => DateTime.TryParseExact((text ?? string.Empty).Trim(), ["dd/MM/yyyy HH:mm", "d/M/yyyy H:mm", "dd/MM/yyyy HH:mm:ss"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var time) ? time : null;
}
