using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật THUẦN dùng chung của các bảng giá theo mốc giờ — giá theo giờ (F-04-02) và phụ phí đến sớm / về muộn (F-04-03): miền giá, số giờ tính, số giờ cuối chưa có giá. Câu báo và mã lỗi thuộc từng module.
/// </summary>
public static class RatePriceRules
{
    /// <summary>Trần giá, số nguyên đồng (R-04-02-17, R-04-03-18).</summary>
    public const decimal MaxPrice = 9_999_999_999_999m;

    /// <summary>Hàm làm gì: kiểm giá là số nguyên đồng trong [0, <see cref="MaxPrice"/>] (R-04-02-17, R-04-03-18). Tham số: <paramref name="price"/> — giá (trống = sai). Trả về: true khi hợp lệ. Tác dụng phụ: không.</summary>
    /// <param name="price">Giá cần kiểm.</param>
    /// <returns>Hợp lệ hay không.</returns>
    public static bool IsValidPrice(decimal? price)
        => price is { } value && value >= 0 && value <= MaxPrice && decimal.Truncate(value) == value;

    /// <summary>Hàm làm gì: tính số giờ tính từ số phút đã trừ ân hạn — chia 60 làm tròn LÊN (R-04-02-34, R-04-03-33). Tham số: <paramref name="billableMinutes"/> — số phút tính (không âm). Trả về: số giờ tính (0 phút ⇒ 0). Tác dụng phụ: không.</summary>
    /// <param name="billableMinutes">Số phút tính.</param>
    /// <returns>Số giờ tính.</returns>
    public static int ChargedHours(int billableMinutes) => (billableMinutes / 60) + (billableMinutes % 60 > 0 ? 1 : 0);

    /// <summary>
    /// Hàm làm gì: tính cảnh báo thiếu mốc của một nhóm mốc (R-04-02-28, R-04-03-31) — chỉ khi tiêu đề đang bật, cách chọn mốc là <see cref="EHourTierMode.LargestNotAbove"/>, nhóm có mốc và mốc nhỏ nhất lớn hơn 1.
    /// Tham số: <paramref name="isActive"/>, <paramref name="mode"/>, <paramref name="smallestHour"/> (trống = không có mốc). Trả về: N = giờ cuối chưa có giá (mốc nhỏ nhất − 1), hoặc <c>null</c> = không cảnh báo. Tác dụng phụ: không.
    /// </summary>
    /// <param name="isActive">Tiêu đề đang bật.</param>
    /// <param name="mode">Cách chọn mốc của khách sạn.</param>
    /// <param name="smallestHour">Số giờ nhỏ nhất của các mốc.</param>
    /// <returns>Giờ cuối chưa có giá hoặc <c>null</c>.</returns>
    public static int? MissingToHour(bool isActive, EHourTierMode mode, int? smallestHour)
        => isActive && mode == EHourTierMode.LargestNotAbove && smallestHour is > 1 ? smallestHour - 1 : null;
}
