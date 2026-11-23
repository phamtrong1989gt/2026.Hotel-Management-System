namespace App.Modules.PMS.Application;

/// <summary>
/// Luật miền giá trị THUẦN của dịch vụ (không đụng CSDL) — một nguồn cho Thêm, Đổi giá thuế phí, Đổi hàng loạt và Nhập Excel:
/// giá niêm yết số nguyên đồng 0…9,999,999,999,999 (R-02-10-9), thuế suất 0…100 ≤ 2 chữ số thập phân (R-02-10-10, A-87 — nới D92 CHO RIÊNG Service), phí dịch vụ 0…100 ≤ 2 chữ số thập phân (R-02-10-11).
/// </summary>
public static class ServiceRules
{
    /// <summary>Giá niêm yết tối đa (đồng) — R-02-10-9; khớp <c>decimal(15,2)</c> và CK của DDL.</summary>
    public const decimal MaxPrice = 9_999_999_999_999m;

    /// <summary>Phần trăm tối đa của thuế suất / phí dịch vụ (R-02-10-10/11; DDL <c>CK_Service_TaxRate</c>, <c>CK_Service_ServiceCharge</c>).</summary>
    public const decimal MaxPercent = 100m;

    /// <summary>Số chữ số thập phân tối đa của thuế suất / phí dịch vụ (DDL <c>decimal(5,2)</c>).</summary>
    public const int PercentDecimals = 2;

    /// <summary>Câu báo giá sai miền (PRICE_RANGE, R-02-10-9).</summary>
    public const string MsgPriceRange = "Giá phải là số nguyên đồng từ 0 đến 9,999,999,999,999";

    /// <summary>Câu báo thuế suất sai miền hoặc quá 2 chữ số thập phân (TAX_RATE_INVALID, R-02-10-10).</summary>
    public const string MsgTaxRate = "Thuế suất phải từ 0 đến 100";

    /// <summary>Câu báo phí dịch vụ ngoài 0…100 (SERVICE_CHARGE_RANGE, R-02-10-11).</summary>
    public const string MsgServiceChargeRange = "Phí dịch vụ phải từ 0 đến 100";

    /// <summary>Câu báo phí dịch vụ quá 2 chữ số thập phân (R-02-10-11).</summary>
    public const string MsgServiceChargeDecimals = "Phí dịch vụ tối đa 2 chữ số thập phân";

    /// <summary>
    /// Hàm làm gì: kiểm giá niêm yết — số nguyên đồng, từ 0 đến <see cref="MaxPrice"/> (số lẻ, số âm hoặc vượt trần bị từ chối).
    /// Tham số: <paramref name="price"/> — giá cần kiểm. Trả về: true khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="price">Giá niêm yết.</param>
    /// <returns>true nếu hợp lệ.</returns>
    public static bool IsValidPrice(decimal price) => price >= 0 && price <= MaxPrice && decimal.Truncate(price) == price;

    /// <summary>
    /// Hàm làm gì: kiểm phần trăm nằm trong 0…100 (chưa xét số chữ số thập phân).
    /// Tham số: <paramref name="value"/> — phần trăm. Trả về: true khi trong miền. Tác dụng phụ: không.
    /// </summary>
    /// <param name="value">Phần trăm cần kiểm.</param>
    /// <returns>true nếu 0 ≤ giá trị ≤ 100.</returns>
    public static bool IsPercentInRange(decimal value) => value >= 0 && value <= MaxPercent;

    /// <summary>
    /// Hàm làm gì: kiểm phần trăm có tối đa <see cref="PercentDecimals"/> chữ số thập phân (vd 10,5 · 5,4 hợp lệ; 5,555 không).
    /// Tham số: <paramref name="value"/> — phần trăm. Trả về: true khi không quá 2 chữ số thập phân. Tác dụng phụ: không.
    /// </summary>
    /// <param name="value">Phần trăm cần kiểm.</param>
    /// <returns>true nếu số chữ số thập phân ≤ 2.</returns>
    public static bool HasValidPercentPrecision(decimal value) => decimal.Round(value, PercentDecimals) == value;

    /// <summary>
    /// Hàm làm gì: kiểm thuế suất — 0…100 và ≤ 2 chữ số thập phân (một câu lỗi chung <see cref="MsgTaxRate"/> cho cả hai điều kiện, theo TAX_RATE_INVALID).
    /// Tham số: <paramref name="taxRate"/> — thuế suất. Trả về: true khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="taxRate">Thuế suất (%).</param>
    /// <returns>true nếu hợp lệ.</returns>
    public static bool IsValidTaxRate(decimal taxRate) => IsPercentInRange(taxRate) && HasValidPercentPrecision(taxRate);

    /// <summary>
    /// Hàm làm gì: kiểm phí dịch vụ — 0…100 và ≤ 2 chữ số thập phân.
    /// Tham số: <paramref name="serviceCharge"/> — phí dịch vụ. Trả về: null khi hợp lệ, ngược lại câu lỗi (<see cref="MsgServiceChargeRange"/> hoặc <see cref="MsgServiceChargeDecimals"/>). Tác dụng phụ: không.
    /// </summary>
    /// <param name="serviceCharge">Phí dịch vụ (%).</param>
    /// <returns>Câu lỗi hoặc null.</returns>
    public static string? ServiceChargeError(decimal serviceCharge)
        => !IsPercentInRange(serviceCharge) ? MsgServiceChargeRange : !HasValidPercentPrecision(serviceCharge) ? MsgServiceChargeDecimals : null;
}
