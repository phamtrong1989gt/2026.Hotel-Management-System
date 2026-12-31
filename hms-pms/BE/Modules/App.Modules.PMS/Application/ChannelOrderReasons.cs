namespace App.Modules.PMS.Application;

/// <summary>Mã lý do của <c>ChannelOrder.ReasonCode</c> và câu người dùng thấy (F-16-07 «Ngoại lệ &amp; mã lỗi»). Màn chỉ hiện câu, không hiện mã.</summary>
public static class ChannelOrderReasons
{
    public const string MissingDefaults = "THIEU_CAU_HINH";
    public const string MissingRoomMap = "CHUA_ANH_XA_LOAI_PHONG";
    public const string NoRooms = "HET_PHONG";
    public const string OverLimit = "VUOT_GIOI_HAN";
    public const string MissingPrice = "THIEU_GIA";
    public const string MissingExchange = "CHUA_CO_TY_GIA";
    public const string CheckedIn = "DON_DA_CHECKIN";
    public const string Cancelled = "DON_DA_HUY";
    public const string BillBalance = "SO_DU_BILL";
    public const string Partial = "MOT_PHAN";
    public const string DuplicateCode = "TRUNG_MA_DON_KENH";
    public const string InvalidData = "DU_LIEU_KHONG_HOP_LE";
    public const string SystemError = "LOI_HE_THONG";
    public const string PastArrival = "NGAY_NHAN_DA_QUA";
    public const string IgnoredBefore = "DA_BO_QUA";
    public const string ReservationGone = "KHONG_THAY_DAT_PHONG";

    public const string MsgPastArrival = "Ngày nhận phòng đã qua, tự tạo hoặc sửa đặt phòng rồi bấm Đã xử lý tay";
    public const string MsgIgnoredBefore = "Đơn này đã được bỏ qua trước đó, kênh vừa gửi bản sửa";
    public const string MsgDefaultsInactive = "Nguồn đặt, đối tác hoặc thanh toán đã chọn cho đơn kênh không còn dùng được, chọn lại ở Cấu hình Hotel Link";
    public const string MsgReopened = "Đơn đã huỷ, kênh gửi lại. Kiểm tra với kênh, chưa có đặt phòng thì tự tạo";
    public const string MsgUnreadable = "Đơn kênh gửi sang không đọc được, xem trên Hotel Link rồi xử lý tay";
    private const string UnknownTypePrefix = "Kênh gửi loại thông báo lạ «";
    private const int UnknownTypeMaxLength = 30;
    public const string MsgPressAgain = "Chưa áp được, bấm lại";

    public const string MsgMissingDefaults = "Chưa chọn nguồn đặt, đối tác, thanh toán cho đơn từ kênh";
    public const string MsgBillBalance = "Phòng còn giao dịch trên bill, xử lý ở Folio rồi huỷ";
    public const string MsgDuplicateCode = "Có hơn một đặt phòng mang mã này";
    public const string MsgSystemError = "Không áp được đơn do lỗi hệ thống, hãy thử lại";
    public const string MsgHandled = "Đơn đã được xử lý, tải lại";
    public const string MsgNoReservationToCancel = "Không có đặt phòng để huỷ";

    public static string MsgUnknownType(string? notificationType)
    {
        var type = notificationType?.Trim() ?? string.Empty;
        return UnknownTypePrefix + (type.Length <= UnknownTypeMaxLength ? type : type[..UnknownTypeMaxLength]) + "», kiểm tra trên Hotel Link rồi xử lý tay";
    }

    /// <summary>Câu của đơn chỉ người xử lý được: «Thử lại» cũng không tự tạo / sửa đặt phòng.</summary>
    public static bool IsManualOnly(string? message)
        => message == MsgUnreadable || message?.StartsWith(UnknownTypePrefix, StringComparison.Ordinal) == true;

    public static string MsgMissingRoomMap(string? channelRoom) => $"Loại phòng {channelRoom} chưa ghép";

    public static string MsgMissingPrice(DateTime night) => $"Kênh không gửi giá đêm {ReservationRules.ShowDate(night)}";

    public static string MsgMissingExchange(string currency) => $"Chưa có tỷ giá {currency}, nhập ở danh mục quốc tịch của hệ thống";

    public static string MsgNoRooms(string? roomType, DateTime night, int missing) => $"Hết {roomType} đêm {ReservationRules.ShowDate(night)}, thiếu {missing} phòng";

    public static string MsgReservationGone(string? reference) => $"Đặt phòng {reference} không còn mang mã đơn này, tự kiểm tra rồi bấm Đã xử lý tay";

    public static string MsgCheckedIn(string? reference) => $"Khách đã nhận phòng, tự sửa ở đặt phòng {reference}";

    public static string MsgCancelled(string? reference) => $"Đặt phòng {reference} đã huỷ, kênh gửi bản sửa";

    /// <summary>Câu ngắn đứng cạnh trạng thái ở danh sách.</summary>
    public static string? Short(string? code, string? message) => code switch
    {
        null => null,
        MissingDefaults => "Chưa chọn mặc định",
        MissingRoomMap => "Loại phòng chưa ghép",
        NoRooms => "Hết phòng",
        OverLimit => "Vượt giới hạn đơn",
        MissingPrice => "Thiếu giá",
        MissingExchange => "Chưa có tỷ giá",
        CheckedIn => "Đã nhận phòng, cần sửa tay",
        Cancelled => "Đặt phòng đã huỷ",
        BillBalance => "Còn giao dịch trên bill",
        Partial => "Mới áp một phần",
        DuplicateCode => "Trùng mã đơn",
        InvalidData => "Dữ liệu chưa hợp lệ",
        SystemError => "Lỗi hệ thống",
        PastArrival => "Ngày nhận đã qua",
        IgnoredBefore => "Đơn đã bỏ qua",
        ReservationGone => "Không thấy đặt phòng",
        _ => message,
    };
}
