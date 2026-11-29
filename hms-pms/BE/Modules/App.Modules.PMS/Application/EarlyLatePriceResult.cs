using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Kết quả tra phụ phí (R-04-03-35/36/38). <see cref="Reason"/> trống = tìm được giá (<see cref="Price"/> có giá trị, 0 là giá hợp lệ); ngược lại là mã lý do và <see cref="Message"/> giải thích, không có giá.
/// </summary>
public sealed record EarlyLatePriceResult
{
    /// <summary>Không có tiêu đề đang bật hoặc không có mốc khớp — bên gọi quyết định xử lý (R-04-03-36).</summary>
    public const string MissingTier = "THIEU_MOC_GIO";

    /// <summary>Đầu vào thiếu hoặc sai (R-04-03-33/38).</summary>
    public const string InputInvalid = "INPUT_INVALID";

    /// <summary>Loại phòng hoặc nhóm không tồn tại / khác khách sạn (R-04-03-2).</summary>
    public const string ReferenceInvalid = "REF_INVALID";

    /// <summary>Số giờ tính vượt mốc cao nhất — trả giá mốc cao nhất (R-04-03-35).</summary>
    public const string AboveHighestTier = "VUOT_MOC_CAO_NHAT";

    /// <summary>Cơ sở giá của phụ phí (R-04-03-35).</summary>
    public const string EalPriceBasis = "EAL";

    /// <summary>Mã lý do không có giá; trống = thành công.</summary>
    public string? Reason { get; init; }

    /// <summary>Giải thích lý do (nêu số giờ thiếu và loại mốc khi thiếu mốc).</summary>
    public string? Message { get; init; }

    /// <summary>Giá (đồng) của thứ tương ứng ngày truyền vào.</summary>
    public decimal? Price { get; init; }

    /// <summary>Cờ NET của mốc được chọn; trống ⇒ bên gọi dùng cờ của dịch vụ phụ phí (R-04-03-35).</summary>
    public bool? IsNET { get; init; }

    /// <summary>Ghi chú kèm giá (<see cref="AboveHighestTier"/>).</summary>
    public string? Notice { get; init; }

    /// <summary>Cơ sở giá — <see cref="EalPriceBasis"/> khi thành công.</summary>
    public string? PriceBasis { get; init; }

    /// <summary>Số giờ tính (R-04-03-33) — có từ khi đầu vào hợp lệ.</summary>
    public int? ChargedHours { get; init; }

    /// <summary>Loại mốc tương ứng <c>EalType</c>.</summary>
    public ETicketPriceEALCheckInItemType? Type { get; init; }

    /// <summary>Tiêu đề đang bật đã dùng.</summary>
    public int? TicketPriceEALCheckInId { get; init; }

    /// <summary>Mốc được chọn.</summary>
    public int? ItemId { get; init; }

    /// <summary>Số giờ của mốc được chọn.</summary>
    public int? ItemHour { get; init; }

    /// <summary>Tìm được giá.</summary>
    public bool Success => Reason is null;
}
