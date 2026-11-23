using System.Globalization;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật THUẦN của mức thuế phí (MOD-02 · F-02-13) — không chạm CSDL, không trạng thái, có test (<c>TaxAndServiceChargeRulesTests</c>): miền <c>Percentage</c> THEO <c>Type</c> (R-02-13-3/4/11), nhận ra «mức đang là mặc định của khách sạn» (R-02-13-10),
/// câu báo chặn, chuẩn hoá số để so trùng. Dùng chung Thêm / Sửa / Nhập Excel / hàng loạt để mọi đường đi qua CÙNG một luật.
/// </summary>
public static class TaxAndServiceChargeRules
{
    /// <summary>Số chữ số thập phân tối đa khi NHẬP mức phí dịch vụ (R-02-13-4; cột lưu 3 chữ số — OQ-M02-005 giữ mặc định 2).</summary>
    public const int MaxDecimals = 2;

    /// <summary>Câu báo khi Loại ngoài miền 0..1 (R-02-13-2, TYPE_INVALID).</summary>
    public const string MsgTypeInvalid = "Loại không hợp lệ";

    /// <summary>Câu báo khi mức thuế ngoài 0 / 5 / 8 / 10 (R-02-13-3, TAX_RATE_INVALID).</summary>
    public const string MsgTaxRateInvalid = "Thuế suất chỉ nhận 0, 5, 8 hoặc 10";

    /// <summary>Câu báo khi mức phí dịch vụ ngoài 0–100 hoặc quá 2 chữ số thập phân (R-02-13-4, PERCENT_RANGE).</summary>
    public const string MsgPercentRange = "Mức phần trăm phải từ 0 đến 100, tối đa 2 chữ số thập phân";

    /// <summary>Câu báo khi trùng cặp (Loại, Mức) trong khách sạn (R-02-13-6, DUPLICATE_LEVEL).</summary>
    public const string MsgDuplicateLevel = "Mức này đã tồn tại";

    /// <summary>
    /// Hàm làm gì: kiểm miền của <c>Percentage</c> THEO <c>Type</c> — Tax chỉ nhận <see cref="HotelDefaults.AllowedTaxRates"/> (0 / 5 / 8 / 10; D92, KHÔNG nới tự do); ServiceCharge nhận 0–100, tối đa <see cref="MaxDecimals"/> chữ số thập phân.
    /// Tham số: <paramref name="type"/> — Loại mức; <paramref name="percentage"/> — số phần trăm (5 nghĩa là 5%). Trả về: <c>null</c> = hợp lệ; ngược lại câu báo lỗi (Loại ngoài miền ⇒ <see cref="MsgTypeInvalid"/>). Tác dụng phụ: không.
    /// </summary>
    /// <param name="type">Loại mức.</param>
    /// <param name="percentage">Số phần trăm.</param>
    /// <returns>Câu báo lỗi hoặc <c>null</c>.</returns>
    public static string? ValidatePercentage(ETaxServiceChargeType type, decimal percentage)
        => type switch
        {
            ETaxServiceChargeType.Tax => HotelDefaults.AllowedTaxRates.Contains(percentage) ? null : MsgTaxRateInvalid,
            ETaxServiceChargeType.ServiceCharge => percentage is >= 0m and <= 100m && decimal.Round(percentage, MaxDecimals) == percentage ? null : MsgPercentRange,
            _ => MsgTypeInvalid,
        };

    /// <summary>
    /// Hàm làm gì: nhận ra «mức đang là mặc định của khách sạn» — mức Tax có <c>Percentage</c> bằng <c>Hotel.DefaultTaxRate</c>, hoặc mức ServiceCharge có <c>Percentage</c> bằng <c>Hotel.DefaultServiceCharge</c> (R-02-13-10; so theo cặp vì hai cột mặc định không phải khoá ngoại).
    /// Tham số: <paramref name="type"/> — Loại mức; <paramref name="percentage"/> — số phần trăm; <paramref name="defaultTax"/> / <paramref name="defaultServiceCharge"/> — hai cột mặc định của khách sạn (null = chưa đặt ⇒ không có mức mặc định loại đó).
    /// Trả về: true khi là mức mặc định. Tác dụng phụ: không.
    /// </summary>
    /// <param name="type">Loại mức.</param>
    /// <param name="percentage">Số phần trăm.</param>
    /// <param name="defaultTax">Thuế suất mặc định của khách sạn.</param>
    /// <param name="defaultServiceCharge">Phí dịch vụ mặc định của khách sạn.</param>
    /// <returns>true nếu là mức mặc định.</returns>
    public static bool IsHotelDefault(ETaxServiceChargeType type, decimal percentage, decimal? defaultTax, decimal? defaultServiceCharge)
        => type switch
        {
            ETaxServiceChargeType.Tax => defaultTax is { } tax && tax == percentage,
            ETaxServiceChargeType.ServiceCharge => defaultServiceCharge is { } charge && charge == percentage,
            _ => false,
        };

    /// <summary>
    /// Hàm làm gì: dựng câu báo chặn xoá / ngừng sử dụng / đổi Loại hoặc Mức của mức mặc định (DEFAULT_LEVEL_LOCKED; R-02-13-10) — nguyên văn của chức năng, theo Loại; «tab 1» = tab «Thông tin chung» của hộp khách sạn.
    /// Tham số: <paramref name="type"/> — Loại của mức bị chặn. Trả về: câu báo. Tác dụng phụ: không.
    /// </summary>
    /// <param name="type">Loại mức bị chặn.</param>
    /// <returns>Câu báo chặn.</returns>
    public static string DefaultLockedMessage(ETaxServiceChargeType type)
        => $"Mức này đang là mức {(type == ETaxServiceChargeType.Tax ? "thuế" : "phí dịch vụ")} mặc định của khách sạn, chọn mức mặc định khác ở tab 1 trước";

    /// <summary>
    /// Hàm làm gì: chuẩn hoá số phần trăm về dạng NGẮN NHẤT (bỏ số 0 thừa: 5,00 ⇒ 5) trước khi so trùng / lưu — so bằng chữ trên SQLite (test) và nhật ký đều ra cùng một dạng. Giá trị không đổi.
    /// Tham số: <paramref name="value"/> — số phần trăm. Trả về: cùng giá trị, ít chữ số thừa nhất. Tác dụng phụ: không.
    /// </summary>
    /// <param name="value">Số phần trăm.</param>
    /// <returns>Số đã chuẩn hoá.</returns>
    public static decimal Normalize(decimal value) => value / 1.000000000000000000000000000000000m;

    /// <summary>
    /// Hàm làm gì: hiện số phần trăm cho dòng nhật ký / câu báo — tối đa 2 chữ số thập phân, dấu chấm thập phân bất biến (5 ⇒ «5», 5,5 ⇒ «5.5»). Tham số: <paramref name="value"/> — số phần trăm. Trả về: chuỗi hiển thị. Tác dụng phụ: không.
    /// </summary>
    /// <param name="value">Số phần trăm.</param>
    /// <returns>Chuỗi hiển thị.</returns>
    public static string FormatPercentage(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
