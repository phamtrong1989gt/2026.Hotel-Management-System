namespace App.Modules.PMS.Application;

/// <summary>
/// Kết quả tra giá giờ (R-04-02-37…39). <see cref="Reason"/> trống = tìm được giá (<see cref="Price"/> có giá trị, 0 là giá hợp lệ); ngược lại là mã lý do và <see cref="Message"/> giải thích, không có giá.
/// </summary>
public sealed record HourPriceResult
{
    /// <summary>Không có tiêu đề đang bật hoặc không có mốc khớp — bên gọi quyết định chặn (R-04-02-38).</summary>
    public const string MissingTier = "THIEU_MOC_GIO";

    /// <summary>Đã chuyển giá ngày mà thiếu ô giá ngày (R-04-02-37 c).</summary>
    public const string MissingDayPrice = "THIEU_GIA";

    /// <summary>Đầu vào thiếu hoặc sai (R-04-02-39).</summary>
    public const string InputInvalid = "INPUT_INVALID";

    /// <summary>Loại phòng hoặc nhóm không tồn tại / khác khách sạn (R-04-02-2).</summary>
    public const string ReferenceInvalid = "REF_INVALID";

    /// <summary>Số giờ tính vượt mốc cao nhất mà chưa chuyển giá ngày — trả giá mốc cao nhất (R-04-02-37 a, b).</summary>
    public const string AboveHighestTier = "VUOT_MOC_CAO_NHAT";

    /// <summary>Cơ sở giá: mốc giờ.</summary>
    public const string HourPriceBasis = "Hour";

    /// <summary>Cơ sở giá: ô giá ngày.</summary>
    public const string DayPriceBasis = "Day";

    /// <summary>Mã lý do không có giá; trống = thành công.</summary>
    public string? Reason { get; init; }

    /// <summary>Giải thích lý do (nêu số giờ tính, ô giá thiếu).</summary>
    public string? Message { get; init; }

    /// <summary>Giá tiền đồng.</summary>
    public decimal? Price { get; init; }

    /// <summary>Cờ giá đã gồm thuế phí của dòng giá đã dùng (trống = theo dịch vụ).</summary>
    public bool? IsNET { get; init; }

    /// <summary>Bộ giá đã dùng: <c>Hour</c> hoặc <c>Day</c>.</summary>
    public string? PriceBasis { get; init; }

    /// <summary>Mốc giờ đã áp (trống khi dùng giá ngày).</summary>
    public int? AppliedHour { get; init; }

    /// <summary>Số giờ tính.</summary>
    public int? ChargedHours { get; init; }

    /// <summary>Lưu ý: trống hoặc <see cref="AboveHighestTier"/>.</summary>
    public string? Notice { get; init; }

    /// <summary>Có giá hay không.</summary>
    public bool Success => Reason is null;
}
