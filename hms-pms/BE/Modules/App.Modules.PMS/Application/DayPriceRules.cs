using System.Globalization;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hằng số và phép kiểm thuần của giá theo ngày (F-04-01) dùng chung cho các lệnh ghi, xem trước và tra giá: giới hạn khoảng ngày, miền giá, định dạng ngày / tiền.
/// </summary>
public static class DayPriceRules
{
    /// <summary>Số ngày tối đa (tính cả hai đầu) của lưới, Áp dụng, Xoá giá và khoảng nguồn Sao chép giá (R-04-01-15).</summary>
    public const int MaxGridDays = 92;

    /// <summary>Số ngày tối đa (tính cả hai đầu) của tra giá theo khoảng ngày (R-04-01-43).</summary>
    public const int MaxLookupDays = 720;

    /// <summary>Giá lớn nhất hợp lệ (R-04-01-8).</summary>
    public const decimal MaxPrice = 9999999999999m;

    /// <summary>Phần trăm điều chỉnh lớn nhất khi sao chép (R-04-01-32).</summary>
    public const decimal MaxAdjustPercent = 1000m;

    /// <summary>Cỡ trang mặc định của bảng xem trước (R-04-01-35).</summary>
    public const int DefaultPreviewPageSize = 50;

    /// <summary>Cỡ trang tối đa của bảng xem trước (R-04-01-35, DC-14).</summary>
    public const int MaxPreviewPageSize = 100;

    /// <summary>Số mã ô tối đa của một lô đếm tham chiếu (R-04-01-28, DC-12).</summary>
    public const int ReferenceBatchSize = 100;

    /// <summary>
    /// Hàm làm gì: cho biết một số có là giá hợp lệ — số nguyên đồng từ 0 đến <see cref="MaxPrice"/> (R-04-01-8; 0 hợp lệ — R-04-01-9).
    /// Tham số: <paramref name="price"/> — giá cần kiểm. Trả về: <c>true</c> khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="price">Giá cần kiểm.</param>
    /// <returns><c>true</c> khi hợp lệ.</returns>
    public static bool IsValidPrice(decimal price)
        => price >= 0m && price <= MaxPrice && price == decimal.Truncate(price);

    /// <summary>
    /// Hàm làm gì: số ngày của khoảng TÍNH CẢ HAI ĐẦU (chỉ dùng phần ngày). Tham số: <paramref name="from"/> — ngày đầu; <paramref name="to"/> — ngày cuối.
    /// Trả về: số ngày (≤ 0 khi ngày cuối đứng trước ngày đầu). Tác dụng phụ: không.
    /// </summary>
    /// <param name="from">Ngày đầu.</param>
    /// <param name="to">Ngày cuối.</param>
    /// <returns>Số ngày của khoảng.</returns>
    public static int InclusiveDays(DateTime from, DateTime to)
        => (to.Date - from.Date).Days + 1;

    /// <summary>
    /// Hàm làm gì: đổi ngày thành chữ <c>yyyy-MM-dd</c> trả cho giao diện (không lệch múi giờ). Tham số: <paramref name="date"/> — ngày. Trả về: chuỗi ngày. Tác dụng phụ: không.
    /// </summary>
    /// <param name="date">Ngày.</param>
    /// <returns>Chuỗi <c>yyyy-MM-dd</c>.</returns>
    public static string IsoDate(DateTime date)
        => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>
    /// Hàm làm gì: đổi ngày thành chữ <c>dd/MM/yyyy</c> dùng trong nhật ký và thông điệp. Tham số: <paramref name="date"/> — ngày. Trả về: chuỗi ngày. Tác dụng phụ: không.
    /// </summary>
    /// <param name="date">Ngày.</param>
    /// <returns>Chuỗi <c>dd/MM/yyyy</c>.</returns>
    public static string DisplayDate(DateTime date)
        => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    /// <summary>
    /// Hàm làm gì: hiện giá có phân tách nghìn (vd <c>700,000</c>) dùng trong nhật ký. Tham số: <paramref name="price"/> — giá. Trả về: chuỗi giá. Tác dụng phụ: không.
    /// </summary>
    /// <param name="price">Giá.</param>
    /// <returns>Chuỗi giá.</returns>
    public static string PriceText(decimal price)
        => price.ToString("#,##0.##", CultureInfo.InvariantCulture);
}
