using System.Globalization;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hằng số và hàm thuần của ĐỢT 3 (A-136): F-08-06 tính tiền phòng hàng loạt, M7 ghi dịch vụ theo số phòng (F-08-02 R-08-02-31…35), F-08-08 điều chỉnh sau Check-out / sau đóng ngày.
/// Mã dòng và câu thông điệp theo SRS (bảng «Ngoại lệ &amp; mã lỗi» của hai tệp chức năng); tên mã có nhãn [AI đề xuất] ở tệp chức năng giữ nguyên.
/// </summary>
public static partial class FolioRules
{
    /// <summary>Mã gán tiền phòng theo ngày (CF-01).</summary>
    public const string BindingRoomDay = "ROOM_DAY";

    /// <summary>Mã gán tiền phòng theo giờ.</summary>
    public const string BindingRoomHour = "ROOM_HOUR";

    /// <summary>Mã gán phụ phí đến sớm.</summary>
    public const string BindingEarlyIn = "EAL_IN";

    /// <summary>Mã gán phụ phí về muộn.</summary>
    public const string BindingLateOut = "EAL_OUT";

    /// <summary>Loại thao tác lô của F-08-06 (EP-16, R-08-06-24).</summary>
    public const string OperationRoomCharge = "TINH_TIEN_PHONG";

    /// <summary>Loại thao tác lô của M7 (R-08-02-31).</summary>
    public const string OperationServiceByRoom = "GHI_DICH_VU_THEO_SO_PHONG";

    /// <summary>Mã chống lặp gốc của lô tối đa 48 ký tự và KHÔNG chứa «#» (lô con «gốc#k», dòng «gốc#k.n» ≤ 64 — DC-08 khoá con).</summary>
    public const int BatchRequestIdMaxLength = 48;

    /// <summary>
    /// Trần CỨNG số dòng của MỘT lần xác nhận ở phạm vi khách sạn (A-131 mục 2: tổng hợp trong bộ nhớ có trần ở máy chủ). Vượt ⇒ <c>ERR-LIMIT</c>, không ghi gì.
    /// [AI-PROPOSED] cùng trần 1000 phòng của lô Buồng phòng (#30); phạm vi MỘT đơn thì trần là CF-10 (R-08-06-23).
    /// </summary>
    public const int MaxBatchRows = 1000;

    /// <summary>Trần số phòng-đơn ứng viên mà một lần xem trước được tính (cả khách sạn) — vượt ⇒ báo thu hẹp bộ lọc (A-131 mục 2) [AI-PROPOSED].</summary>
    public const int MaxPreviewCandidates = 2000;

    /// <summary>Dòng hợp lệ của lô.</summary>
    public const string RowValid = "HOP_LE";

    /// <summary>Phòng-đơn không còn Checkin (R-08-06-15, R-08-02-31).</summary>
    public const string RowNotCheckin = "PHONG_KHONG_CON_CHECKIN";

    /// <summary>Thiếu giá đêm đã chốt / ô giá ngày (R-08-06-15).</summary>
    public const string RowMissingPrice = "THIEU_GIA";

    /// <summary>Thiếu mốc giờ / mốc phụ phí (R-08-06-15).</summary>
    public const string RowMissingTier = "THIEU_MOC_GIO";

    /// <summary>Đã có giao dịch tiền phòng của ô (R-08-06-14).</summary>
    public const string RowDuplicate = "TRUNG";

    /// <summary>Dòng chỉ xem: giờ ra chưa xác nhận (R-08-06-10).</summary>
    public const string RowNoCheckout = "CHUA_CO_GIO_RA";

    /// <summary>Số tiền tính lại lệch xem trước (R-08-06-17) [AI đề xuất tên mã].</summary>
    public const string RowReconfirm = "CAN_XAC_NHAN_LAI";

    /// <summary>Dòng của lô gặp lỗi bất ngờ (không phải mã nghiệp vụ).</summary>
    public const string RowUnexpected = "ERR-ROW";

    /// <summary>
    /// Mã lưu cho một dòng bị từ chối: mã nghiệp vụ nếu có; từ chối theo Ô nhập (có <paramref name="field"/>) không mang mã ⇒ <c>ERR-INPUT</c>; không có cả hai là lỗi hệ thống ⇒ <c>ERR-ROW</c>,
    /// để bảng kết quả xem lại không nói «Dữ liệu chưa hợp lệ» khi người dùng không nhập sai gì.
    /// </summary>
    public static string RejectedRowCode(string? resultCode, string? field)
        => resultCode is { Length: > 0 } ? resultCode : string.IsNullOrEmpty(field) ? RowUnexpected : CodeErrInput;

    /// <summary>Khách sạn chưa gán dịch vụ cho mã của biến thể (R-08-06-4) [AI đề xuất tên mã].</summary>
    public const string CodeNotConfigured = "NOT_CONFIGURED";

    /// <summary>Vượt trần dòng (R-08-06-23, R-08-08-23).</summary>
    public const string CodeErrLimit = "ERR-LIMIT";

    /// <summary>Lô của cùng mã chống lặp đang chạy ở yêu cầu khác.</summary>
    public const string CodeBatchRunning = "BATCH_RUNNING";

    /// <summary>Danh sách dòng, hoặc loại tiền phòng, của lệnh gửi lại / thử lại khác lô đã tạo.</summary>
    public const string CodeItemsMismatch = "ITEMS_MISMATCH";

    /// <summary>Lô không ở trạng thái thử lại / tiếp tục được.</summary>
    public const string CodeBatchStateInvalid = "BATCH_STATE_INVALID";

    /// <summary>Giờ ra tính tiền gửi kèm không hợp lệ [AI-PROPOSED].</summary>
    public const string CodeCheckoutTimeInvalid = "CHECKOUT_TIME_INVALID";

    /// <summary>F-08-08: đơn không thoả điều kiện mở (R-08-08-3).</summary>
    public const string CodeNotEligible = "NOT_ELIGIBLE";

    /// <summary>F-08-08: gốc ngoài tập hợp lệ (R-08-08-6).</summary>
    public const string CodeRootNotAllowed = "ROOT_NOT_ALLOWED";

    /// <summary>F-08-08: số lượng vượt số còn lại.</summary>
    public const string CodeQtyExceeds = "QTY_EXCEEDS";

    /// <summary>F-08-08: số tiền vượt phần còn lại.</summary>
    public const string CodeAmountExceeds = "AMOUNT_EXCEEDS";

    /// <summary>F-08-08: phần trăm sai.</summary>
    public const string CodePercentInvalid = "PERCENT_INVALID";

    /// <summary>F-08-08: bill điều chỉnh đang có số dư khác 0 (R-08-08-15).</summary>
    public const string CodeBillNotEmpty = "BILL_NOT_EMPTY";

    /// <summary>F-08-08: bill bị chạm khác 0 sau điều chỉnh (R-08-08-16).</summary>
    public const string CodeBillNotZero = "BILL_NOT_ZERO";

    /// <summary>F-08-08: dịch vụ không dùng được ở chế độ Adjustment (R-08-08-20) [AI đề xuất tên mã].</summary>
    public const string CodeServiceNotAllowed = "SERVICE_NOT_ALLOWED";

    /// <summary>F-08-08: cờ tiền mặt thật sai diện (R-08-08-14).</summary>
    public const string CodeCashFlagInvalid = "CASH_FLAG_INVALID";

    /// <summary>PostMode 1 — dòng của F-08-08 (R-08-08-2).</summary>
    public const byte PostModeAdjustment = 1;

    /// <summary>Câu báo khi dịch vụ lô (repository lô / tra giá) chưa được nối ở máy chủ.</summary>
    public const string MsgBatchNotWired = "Máy chủ chưa cấu hình chức năng ghi theo lô, hãy báo quản trị";

    /// <summary>Câu ERR-LIMIT của lô một đơn (R-08-06-23) [AI đề xuất câu chữ].</summary>
    public static string MsgBatchLimit(int max) => $"Mỗi lô tối đa {Num(max)} dòng";

    /// <summary>Câu ERR-LIMIT của một lần điều chỉnh (R-08-08-23).</summary>
    public static string MsgAdjustLimit(int max) => $"Mỗi lần điều chỉnh tối đa {Num(max)} dòng";

    /// <summary>Câu «Khách sạn chưa cấu hình dịch vụ [loại]» của biến thể (R-08-06-4).</summary>
    public static string MsgRoomChargeNotConfigured(string bindingCode) => "Khách sạn chưa cấu hình dịch vụ " + RoomChargeName(bindingCode);

    /// <summary>Câu từ chối khi gửi lại cùng mã nhưng đổi loại tiền phòng: loại đang gửi CHƯA ghi (decisions #105).</summary>
    public static string MsgBatchOtherBinding(string createdBinding)
        => $"Lần gửi trước là {RoomChargeName(createdBinding)}, khác loại đang chọn nên lần này chưa ghi gì. Hãy đóng hộp, xem lại sổ giao dịch rồi mở lại để ghi";

    /// <summary>Tên loại tiền phòng dùng giữa câu báo.</summary>
    private static string RoomChargeName(string bindingCode) => bindingCode switch
    {
        BindingRoomHour => "tiền phòng theo giờ",
        BindingEarlyIn => "phụ phí đến sớm",
        BindingLateOut => "phụ phí về muộn",
        _ => "tiền phòng theo ngày",
    };

    /// <summary>Tiêu đề hộp của biến thể (R-08-06-21).</summary>
    public static string RoomChargeTitle(string bindingCode) => bindingCode switch
    {
        BindingRoomHour => "THÊM GIAO DỊCH TIỀN PHÒNG THEO GIỜ",
        BindingEarlyIn => "THÊM GIAO DỊCH PHÁT SINH CHECKIN SỚM",
        BindingLateOut => "THÊM GIAO DỊCH PHÁT SINH CHECKOUT MUỘN",
        _ => "THÊM GIAO DỊCH TIỀN PHÒNG THEO NGÀY ĐÊM",
    };

    /// <summary>Câu THIEU_GIA của biến thể ngày (R-08-06-15).</summary>
    public static string MsgMissingNightPrice(DateTime date) => $"Không tồn tại giá phòng đã chốt cho ngày {FormatDate(date)}, vui lòng kiểm tra lại";

    /// <summary>Câu PHONG_KHONG_CON_CHECKIN của F-08-06 (R-08-06-15).</summary>
    public const string MsgNotCheckin = "Trạng thái CHECKIN mới tự động tính toán được";

    /// <summary>Câu PHONG_KHONG_CON_CHECKIN của M7 (R-08-02-31).</summary>
    public static string MsgRoomNoCheckin(string roomCode) => $"Phòng {roomCode} không có đơn đang In-house";

    /// <summary>Câu TRUNG (R-08-06-15).</summary>
    public const string MsgRoomChargeDuplicate = "Đã tồn tại giao dịch hệ thống";

    /// <summary>Câu dòng chỉ xem (R-08-06-10).</summary>
    public const string MsgNoCheckoutYet = "Chỉ xem, ghi khi Check-out";

    /// <summary>Câu «Cần xác nhận lại» kèm số tiền mới (R-08-06-17).</summary>
    public static string MsgReconfirm(decimal expected, decimal actual) => $"Cần xác nhận lại: số tiền đổi so với xem trước ({FormatMoney(expected)} → {FormatMoney(actual)})";

    /// <summary>Câu NOT_ELIGIBLE (R-08-08-3).</summary>
    public const string MsgAdjustNotEligible = "Đơn chưa có Folio đã đóng sổ hoặc thanh toán của ngày đã đóng, hãy Huỷ giao dịch rồi ghi mới ở màn Folio";

    /// <summary>Dòng kèm khi đơn có giảm giá / đền bù của ngày đã qua (R-08-08-3).</summary>
    public const string MsgAdjustNotEligibleDiscount = "Sai giảm giá toàn đơn hoặc đền bù của ngày đã qua: hãy ghi giao dịch bù ở ngày hôm nay";

    /// <summary>Câu lý do bắt buộc của F-08-08 (R-08-08-19).</summary>
    public const string MsgAdjustAfterReason = "Hãy nhập lý do điều chỉnh";

    /// <summary>Câu gốc đã đảo dấu (R-08-08-13).</summary>
    public const string MsgAlreadyReversed = "Giao dịch này đã được đảo dấu";

    /// <summary>Câu gốc ngoài tập (R-08-08-6).</summary>
    public static string MsgRootNotAllowed(string why) => $"Giao dịch này không điều chỉnh bằng Điều chỉnh sau Check-out được: {why}";

    /// <summary>Câu QTY_EXCEEDS (R-08-08-5).</summary>
    public static string MsgQtyExceeds(decimal remain) => $"Số lượng điều chỉnh vượt số lượng còn lại {Num(remain)}";

    /// <summary>Câu AMOUNT_EXCEEDS (R-08-08-9).</summary>
    public static string MsgAmountExceeds(decimal remain) => $"Số tiền điều chỉnh vượt phần còn lại {FormatMoney(remain)} của giao dịch gốc";

    /// <summary>Câu BILL_NOT_EMPTY (R-08-08-15).</summary>
    public static string MsgBillNotEmpty(int page, decimal balance) => $"Bill (sổ quỹ chung, trang {page}) đang có số dư {FormatMoney(balance)}, hãy chọn bill có số dư 0 hoặc bill trống";

    /// <summary>Câu BILL_NOT_ZERO (R-08-08-16).</summary>
    public static string MsgBillNotZero(int page) => $"Số dư của bill (sổ quỹ chung, trang {page}) sau điều chỉnh khác 0, không ghi";

    /// <summary>
    /// Ứng viên của biến thể theo trạng thái / loại thuê / ngày (R-08-06-5…8, phần KHÔNG cần tra giá): Checkin; ngày ⇒ thuê ngày và ngày trả &gt; ngày hệ thống; giờ ⇒ thuê giờ;
    /// đến sớm ⇒ thuê ngày và phần ngày của giờ vào thực = ngày hệ thống; về muộn ⇒ thuê ngày và phần ngày của ngày trả = ngày hệ thống. Ngưỡng phút (&gt; MinutesBlock) kiểm ở <see cref="EarlyMinutes"/> / <see cref="LateMinutes"/>.
    /// </summary>
    public static bool IsRoomChargeCandidate(string bindingCode, ReservationRoom room, DateTime systemDate)
    {
        if (room.Status != EReservationRoomStatus.Checkin)
            return false;
        var date = systemDate.Date;
        return bindingCode switch
        {
            BindingRoomDay => room.RentalType == ERentalType.Day && room.CheckOutTime.Date > date,
            BindingRoomHour => room.RentalType == ERentalType.Hour,
            // Đồng hồ chưa tới ngày hệ thống thì giờ vào thực mang ngày đồng hồ ⇒ nhận thêm theo ngày hệ thống lúc Check-in (<c>StatusDateSystem</c>).
            BindingEarlyIn => room.RentalType == ERentalType.Day
                && ((room.ActualCheckInTime ?? room.CheckInTime).Date == date || room.StatusDateSystem == DateOnly.FromDateTime(date)),
            BindingLateOut => room.RentalType == ERentalType.Day && room.CheckOutTime.Date == date,
            _ => false,
        };
    }

    /// <summary>Số phút nguyên giữa hai mốc, CẮT giây (70 phút 59 giây ⇒ 70 — R-08-06-6); âm ⇒ 0.</summary>
    public static int WholeMinutes(DateTime from, DateTime to) => to <= from ? 0 : (int)Math.Floor((to - from).TotalMinutes);

    /// <summary>Số phút đến sớm (R-08-06-7): giờ chuẩn nhận phòng (phòng-đơn, trống thì CF-07) của NGÀY vào thực trừ giờ vào thực.</summary>
    public static int EarlyMinutes(ReservationRoom room, string? hotelStdCheckIn)
    {
        var actualIn = room.ActualCheckInTime ?? room.CheckInTime;
        var std = room.StdCheckInTime ?? ParseTime(hotelStdCheckIn, new TimeOnly(14, 0));
        return WholeMinutes(actualIn, actualIn.Date.Add(std.ToTimeSpan()));
    }

    /// <summary>Số phút về muộn (R-08-06-8): giờ ra tính tiền trừ giờ chuẩn trả phòng (phòng-đơn, trống thì CF-07) của NGÀY trả.</summary>
    public static int LateMinutes(ReservationRoom room, string? hotelStdCheckOut, DateTime chargedTo)
    {
        var std = room.StdCheckOutTime ?? ParseTime(hotelStdCheckOut, new TimeOnly(12, 0));
        return WholeMinutes(room.CheckOutTime.Date.Add(std.ToTimeSpan()), chargedTo);
    }

    /// <summary>Đọc «HH:mm» của cấu hình khách sạn; sai dạng ⇒ giá trị mặc định.</summary>
    public static TimeOnly ParseTime(string? value, TimeOnly fallback)
        => TimeOnly.TryParse(value, CultureInfo.InvariantCulture, out var parsed) ? parsed : fallback;

    /// <summary>
    /// Giao dịch là tiền phòng GỐC chiếm ô (R-08-06-14 «một cách đếm duy nhất»; cùng định nghĩa với VW-06 và kiểm NA-06 <see cref="FolioRoomChargeNightAuditCheck"/>):
    /// không ở trang 100, KHÔNG là dòng điều chỉnh một phần (<c>ReferentType</c> 2), KHÔNG là dòng của F-08-08 (<c>PostMode</c> 1).
    /// </summary>
    public static bool IsRoomChargeRoot(int page, byte? referentType, byte? postMode)
        => page != CancelledPage && referentType != 2 && postMode != PostModeAdjustment;

    /// <summary>Trạng thái nhóm Cuối (Folio của phòng-đơn đã đóng sổ — R-08-08-3).</summary>
    public static bool IsFinalGroup(EReservationRoomStatus status) => !IsOpenGroup(status);
}
