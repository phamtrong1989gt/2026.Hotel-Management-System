namespace App.Modules.PMS.Application;

/// <summary>Mã trạng thái của một ô xem trước sao chép giá (R-04-01-34).</summary>
public static class DayPriceCopyStatus
{
    /// <summary>Nguồn chưa có bản ghi — bỏ qua.</summary>
    public const string SkipSourceEmpty = "BO_QUA_NGUON_TRONG";

    /// <summary>Đích đã có giá và chế độ Bỏ qua — bỏ qua.</summary>
    public const string SkipTargetHasPrice = "BO_QUA_DICH_CO_GIA";

    /// <summary>Giá mới nhỏ hơn 0 — lỗi.</summary>
    public const string ErrorNegative = "LOI_GIA_AM";

    /// <summary>Giá mới lớn hơn trần — lỗi.</summary>
    public const string ErrorOverMax = "LOI_VUOT_TRAN";

    /// <summary>Ghi đè nhưng giá và cờ NET không đổi — bỏ qua.</summary>
    public const string SkipUnchanged = "BO_QUA_KHONG_DOI";

    /// <summary>Sẽ tạo ô mới.</summary>
    public const string Create = "TAO_MOI";

    /// <summary>Sẽ cập nhật ô đã có.</summary>
    public const string Update = "CAP_NHAT";
}
