namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Mã lỗi ghi ở cột <c>ChannelSyncLog.ErrorCode</c>.</summary>
public static class HotelLinkErrorCodes
{
    public static string Code(this HotelLinkErrorKind kind) => kind switch
    {
        HotelLinkErrorKind.XacThuc => "XAC_THUC",
        HotelLinkErrorKind.TamThoi => "TAM_THOI",
        HotelLinkErrorKind.VinhVien => "VINH_VIEN",
        _ => "KHONG_RO",
    };
}
