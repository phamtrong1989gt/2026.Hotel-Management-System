using System.Globalization;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Nhật ký đổi giá trị của tham số ca (R-10-06-20 / 21): MỘT dòng mỗi trường đổi, dạng «trường: cũ → mới»; tắt công tắc ghi giá trị mới là «(trống)». Sáu giá trị là cấu hình khách sạn (không phải dữ liệu cá nhân) nên ghi đầy đủ.</summary>
public static class ShiftChangeLog
{
    /// <summary>Dòng khi tạo dòng cấu hình mà cả sáu giá trị bằng mặc định.</summary>
    public const string CreatedWithDefaults = "Tạo cấu hình ca (giữ mặc định)";

    private const string Empty = "(trống)";

    /// <summary>Hàm làm gì: liệt kê trường đổi giữa hai bộ giá trị. Tham số: <paramref name="before"/> — trước (dòng mới ⇒ mặc định); <paramref name="after"/> — sau. Trả về: các dòng nhật ký (rỗng khi y nguyên). Tác dụng phụ: không.</summary>
    /// <param name="before">Giá trị trước.</param>
    /// <param name="after">Giá trị sau.</param>
    /// <returns>Danh sách dòng nhật ký.</returns>
    public static List<string> Changed(ShiftSetting before, ShiftSetting after)
    {
        var lines = new List<string>();
        Add(lines, "DifferenceThreshold", Money(before.DifferenceThreshold), Money(after.DifferenceThreshold));
        Add(lines, "PayoutApprovalLimit", Money(before.PayoutApprovalLimit), Money(after.PayoutApprovalLimit));
        Add(lines, "MaxRecountCount", Number(before.MaxRecountCount), Number(after.MaxRecountCount));
        Add(lines, "AllowOtherShiftCarryOver", Flag(before.AllowOtherShiftCarryOver), Flag(after.AllowOtherShiftCarryOver));
        Add(lines, "SharedCashDrawer", Flag(before.SharedCashDrawer), Flag(after.SharedCashDrawer));
        Add(lines, "MaxShiftHours", Number(before.MaxShiftHours), Number(after.MaxShiftHours));
        return lines;
    }

    private static void Add(List<string> lines, string label, string before, string after)
    {
        if (!string.Equals(before, after, StringComparison.Ordinal))
            lines.Add($"{label}: {before} → {after}");
    }

    private static string Money(decimal? value) => value is { } v ? v.ToString("0", CultureInfo.InvariantCulture) : Empty;

    private static string Number(int? value) => value is { } v ? v.ToString(CultureInfo.InvariantCulture) : Empty;

    private static string Flag(bool value) => value ? "Bật" : "Tắt";
}
