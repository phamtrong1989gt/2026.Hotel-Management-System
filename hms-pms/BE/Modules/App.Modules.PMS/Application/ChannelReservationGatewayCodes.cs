namespace App.Modules.PMS.Application;

/// <summary>Mã kết quả của cổng kênh (R-06-02-35, R-06-04-32, R-06-08-30).</summary>
public static class ChannelReservationGatewayCodes
{
    public const string Ok = "OK";
    public const string Exists = "DA_TON_TAI";
    public const string NotFound = "DON_KHONG_TON_TAI";
    public const string NoRooms = "HET_PHONG";
    public const string OverLimit = "VUOT_GIOI_HAN";
    public const string MissingPrice = "THIEU_GIA";
    public const string InvalidData = "DU_LIEU_KHONG_HOP_LE";
    public const string CheckedIn = "DON_DA_CHECKIN";
    public const string Cancelled = "DON_DA_HUY";
    public const string BillBalance = "SO_DU_BILL";
    public const string Partial = "MOT_PHAN";
    public const string DuplicateCode = "TRUNG_MA_DON_KENH";

    /// <summary>Khoá đang bận — thử lại, KHÔNG tính vào số lần (R-16-07-13).</summary>
    public const string PastArrival = "NGAY_NHAN_DA_QUA";
    public const string MissingDefaults = "THIEU_CAU_HINH";

    public const string Busy = "BAN";

    public const string SystemError = "LOI_HE_THONG";
}
