using System.Globalization;
using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dòng nhật ký đổi giá trị của Folio (A-67): MỘT dòng mỗi trường, dạng «trường: cũ → mới» (cấu hình, R-08-10-16 / 17 — ba giá trị là cấu hình khách sạn nên ghi đầy đủ) hoặc «Tên trường: đã đổi» (thông tin khách, R-08-01-29 — bản sao dữ liệu cá nhân, KHÔNG ghi giá trị).
/// Dùng <see cref="ChangeLogText"/> của lõi cho cờ (lessons #2).
/// </summary>
public static class FolioChangeLog
{
    /// <summary>Dòng khi tạo dòng cấu hình mà cả ba giá trị bằng mặc định (R-08-10-16 [AI-PROPOSED phần tạo dòng]).</summary>
    public const string SettingCreatedWithDefaults = "Tạo cấu hình Folio (giữ mặc định)";

    /// <summary>Hàm làm gì: liệt kê trường đổi của cấu hình. Tham số: <paramref name="before"/> — trước (dòng mới ⇒ mặc định); <paramref name="after"/> — sau. Trả về: danh sách dòng nhật ký. Tác dụng phụ: không.</summary>
    /// <param name="before">Giá trị trước.</param>
    /// <param name="after">Giá trị sau.</param>
    /// <returns>Danh sách dòng nhật ký.</returns>
    public static List<string> SettingChanged(FolioSetting before, FolioSetting after)
    {
        var lines = new List<string>();
        Add(lines, "MaxPage", before.MaxPage.ToString(CultureInfo.InvariantCulture), after.MaxPage.ToString(CultureInfo.InvariantCulture));
        Add(lines, "MaxQuantity", FolioRules.Num(before.MaxQuantity), FolioRules.Num(after.MaxQuantity));
        Add(lines, "AllowManualHourPrice", ChangeLogText.FlagText(before.AllowManualHourPrice, "Bật", "Tắt"), ChangeLogText.FlagText(after.AllowManualHourPrice, "Bật", "Tắt"));
        return lines;
    }

    /// <summary>Hàm làm gì: liệt kê ô thông tin khách đổi — chỉ «Tên trường: đã đổi», KHÔNG ghi giá trị cũ hay mới (R-08-01-29). Trả về: danh sách dòng nhật ký. Tác dụng phụ: không.</summary>
    /// <param name="before">Giá trị trước (bill chưa có dòng ⇒ dòng rỗng).</param>
    /// <param name="after">Giá trị sau.</param>
    /// <returns>Danh sách dòng nhật ký.</returns>
    public static List<string> PageInfoChanged(FolioPageInfo before, FolioPageInfo after)
    {
        var lines = new List<string>();
        Mark(lines, "ReceiverName", before.ReceiverName, after.ReceiverName);
        Mark(lines, "ReceiverAddress", before.ReceiverAddress, after.ReceiverAddress);
        Mark(lines, "ReceiverTaxCode", before.ReceiverTaxCode, after.ReceiverTaxCode);
        Mark(lines, "ReceiverPhone", before.ReceiverPhone, after.ReceiverPhone);
        Mark(lines, "ReceiverEmail", before.ReceiverEmail, after.ReceiverEmail);
        Mark(lines, "Note", before.Note, after.Note);
        return lines;
    }

    private static void Add(List<string> lines, string label, string before, string after)
    {
        if (!string.Equals(before, after, StringComparison.Ordinal))
            lines.Add($"{label}: {before} → {after}");
    }

    private static void Mark(List<string> lines, string label, string? before, string? after)
    {
        if (!string.Equals(before, after, StringComparison.Ordinal))
            lines.Add($"{label}: đã đổi");
    }
}
