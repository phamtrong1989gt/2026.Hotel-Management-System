using App.Modules.PMS.Application.HotelLink;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Luật thuần và câu chữ của trang Cấu hình Hotel Link.</summary>
public static class ChannelConfigRules
{
    public const string SourceFull = "FULL";
    public const string SourceMap = "MAP";

    public const string MsgSaveConnectionFirst = "Lưu mã khách sạn và khoá trước";
    public const string MsgPropertyCodeRequired = "Mã trên Hotel Link không được để trống";
    public const string MsgAuthKeyRequired = "Khoá xác thực không được để trống";
    public const string MsgHasRoomMap = "Bỏ ghép hết loại phòng trước khi đổi mã khách sạn trên Hotel Link";
    public const string MsgNoSystemDate = "Khách sạn chưa có ngày hệ thống";
    public const string MsgDuplicateRoom = "Loại này đã ghép ở dòng khác";
    public const string MsgUnknownRoom = "Lấy lại loại phòng từ Hotel Link rồi chọn lại";
    public const string MsgUnknownRoomType = "Loại phòng không còn dùng được, tải lại trang";
    public const string MsgDefaultUnavailable = "Bản ghi không còn dùng được, chọn lại";
    public const string MsgSecretUnreadable = "Khoá xác thực đã lưu không đọc được, nhập lại khoá";
    public const string MsgThrottled = "Vừa thực hiện, thử lại sau vài giây";
    public const string MsgConflict = "Cấu hình vừa được người khác thay đổi, vui lòng tải lại rồi lưu lại.";

    public const string MsgChangedDuringCall = "Cấu hình vừa đổi trong lúc kiểm tra, bấm lại";

    public const string ScopeTest = "Kiểm tra kết nối";
    public const string ScopeFetch = "Lấy loại phòng";

    public const string BandOff = "off";
    public const string BandUnset = "unset";
    public const string BandFailed = "failed";
    public const string BandTest = "test";
    public const string BandNoPush = "noPush";
    public const string BandOk = "ok";

    /// <summary>Mức đáng chú ý nhất của dải trạng thái, tính trên cấu hình ĐÃ LƯU.</summary>
    public static string Band(bool active, bool connected, bool? lastAuthOk, EChannelMode mode, bool pushEnabled)
    {
        if (!active) return BandOff;
        if (!connected) return BandUnset;
        if (lastAuthOk == false) return BandFailed;
        if (mode == EChannelMode.Test) return BandTest;
        return pushEnabled ? BandOk : BandNoPush;
    }

    /// <summary>Điều kiện chuyển Chạy thật (R-16-01-7): trả MỘT câu liệt kê điều còn thiếu, <c>null</c> = đủ.</summary>
    public static string? NotReady(bool connected, bool? lastAuthOk, int mappedRooms, bool hasDefaults)
    {
        var missing = new List<string>();
        if (!connected) missing.Add("lưu mã khách sạn và khoá");
        if (lastAuthOk != true) missing.Add("kiểm tra kết nối đạt");
        if (mappedRooms == 0) missing.Add("ghép ít nhất một loại phòng");
        if (!hasDefaults) missing.Add("chọn đủ nguồn đặt phòng, đối tác, hình thức thanh toán mặc định");
        return missing.Count == 0 ? null : $"Chưa chuyển sang Chạy thật được, còn thiếu: {string.Join("; ", missing)}.";
    }

    /// <summary>Câu cho người dùng khi một lệnh Hotel Link hỏng.</summary>
    public static string LinkFailure<T>(HotelLinkResult<T> result) => result.Error switch
    {
        HotelLinkErrorKind.XacThuc when result.AccountRejected => "Hotel Link từ chối tài khoản API của máy chủ. Liên hệ người quản trị máy chủ.",
        HotelLinkErrorKind.XacThuc => "Hotel Link từ chối khoá",
        HotelLinkErrorKind.TamThoi => "Hotel Link chưa trả lời, thử lại sau ít phút",
        HotelLinkErrorKind.VinhVien => $"Hotel Link báo lỗi: {result.Message}",
        _ => "Hotel Link trả lời không đọc được, thử lại sau",
    };
}
