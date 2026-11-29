using System.Globalization;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật THUẦN (không chạm CSDL) của giá và ngưỡng tồn sản phẩm (R-02-11-7 / 8) — dùng chung cho Thêm, Sửa, Đổi giá và hai lượt Nhập Excel.
/// </summary>
public static class ProductRules
{
    /// <summary>Trần giá (số nguyên đồng) — R-02-11-7.</summary>
    public const decimal MaxPrice = 9_999_999_999_999m;

    /// <summary>Trần ngưỡng tồn theo cột <c>decimal(10,2)</c>.</summary>
    public const decimal MaxInventory = 99_999_999.99m;

    /// <summary>Thông điệp PRICE_RANGE (R-02-11-7).</summary>
    public const string MsgPriceRange = "Giá phải là số nguyên đồng từ 0 đến 9,999,999,999,999";

    /// <summary>Thông điệp khi tồn tối đa nhỏ hơn tồn tối thiểu (R-02-11-8).</summary>
    public const string MsgMaxLessThanMin = "Tồn tối đa không được nhỏ hơn tồn tối thiểu";

    /// <summary>Tên trường «Tồn tối thiểu» dùng trong thông điệp.</summary>
    public const string LabelMinimumInventory = "Tồn tối thiểu";

    /// <summary>Tên trường «Tồn tối đa» dùng trong thông điệp.</summary>
    public const string LabelMaximumInventory = "Tồn tối đa";

    /// <summary>Hàm làm gì: kiểm giá là số nguyên đồng trong [0, <see cref="MaxPrice"/>] (R-02-11-7). Tham số: <paramref name="price"/>. Trả về: true khi hợp lệ. Tác dụng phụ: không.</summary>
    /// <param name="price">Giá cần kiểm.</param>
    /// <returns>true khi hợp lệ.</returns>
    public static bool IsValidPrice(decimal price)
        => price >= 0 && price <= MaxPrice && decimal.Truncate(price) == price;

    /// <summary>
    /// Hàm làm gì: kiểm một ngưỡng tồn (R-02-11-8): trống thì bỏ qua; ≥ 0, tối đa 2 chữ số thập phân, không vượt <see cref="MaxInventory"/>.
    /// Tham số: <paramref name="value"/> — giá trị; <paramref name="label"/> — tên trường trong thông điệp. Trả về: thông điệp lỗi hoặc null khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="value">Ngưỡng tồn.</param>
    /// <param name="label">Tên trường.</param>
    /// <returns>Thông điệp lỗi hoặc null.</returns>
    public static string? InventoryError(decimal? value, string label)
    {
        if (value is not { } number) return null;
        if (number < 0 || decimal.Round(number, 2) != number) return $"{label} phải từ 0 và tối đa 2 chữ số thập phân";
        if (number > MaxInventory) return $"{label} không được vượt quá {MaxInventory.ToString("N2", CultureInfo.InvariantCulture)}";
        return null;
    }
}
