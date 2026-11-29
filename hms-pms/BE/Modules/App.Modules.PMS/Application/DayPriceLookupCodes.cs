namespace App.Modules.PMS.Application;

/// <summary>Mã của hợp đồng tra giá ngày VW-08 (R-04-01-40…44).</summary>
public static class DayPriceLookupCodes
{
    /// <summary>Kiểu thuê duy nhất bộ giá ngày nhận (cũng là <c>PriceBasis</c> trả về).</summary>
    public const string Day = "Day";

    /// <summary>Lý do thiếu giá: không có ô giá.</summary>
    public const string MissingPrice = "THIEU_GIA";

    /// <summary>Từ chối cả lời gọi: thiếu hoặc sai đầu vào, khác khách sạn.</summary>
    public const string InputInvalid = "INPUT_INVALID";

    /// <summary>Từ chối cả lời gọi: khoảng ngày vượt 720 ngày.</summary>
    public const string RangeTooLarge = "RANGE_TOO_LARGE_720";

    /// <summary>Thông điệp của <see cref="InputInvalid"/> [AI-PROPOSED câu chữ].</summary>
    public const string InputInvalidMessage = "Dữ liệu tra giá không hợp lệ";
}
