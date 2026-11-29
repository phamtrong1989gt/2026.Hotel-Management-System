using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dựng dòng nhật ký đổi giá trị của ô giá ngày (R-04-01-46, A-67): MỘT dòng cho mỗi trường nghiệp vụ đổi (Giá, Giá đã gồm thuế phí) của mỗi ô, dạng «trường: cũ → mới» kèm ngày, loại phòng, nhóm để người đọc biết ô nào.
/// </summary>
public static class DayPriceChangeLog
{
    /// <summary>
    /// Hàm làm gì: các dòng nhật ký của một ô đổi — chỉ trường có giá trị đổi. Tham số: <paramref name="change"/> — ô đổi; <paramref name="roomTypeCode"/> — mã loại phòng; <paramref name="groupName"/> — tên nhóm nguồn khách.
    /// Trả về: 0..2 dòng. Tác dụng phụ: không.
    /// </summary>
    /// <param name="change">Ô đổi.</param>
    /// <param name="roomTypeCode">Mã loại phòng.</param>
    /// <param name="groupName">Tên nhóm nguồn khách.</param>
    /// <returns>Các dòng nhật ký.</returns>
    public static List<string> Lines(DayPriceChange change, string roomTypeCode, string groupName)
    {
        var cell = $"(ngày {DayPriceRules.DisplayDate(change.Cell.Date)}, loại phòng {ChangeLogText.Quote(roomTypeCode)}, nhóm {ChangeLogText.Quote(groupName)})";
        var lines = new List<string>(2);
        if (change.OldPrice != change.NewPrice)
            lines.Add($"Giá: {PriceOrEmpty(change.OldPrice)} → {PriceOrEmpty(change.NewPrice)} {cell}");
        if (change.OldIsNet != change.NewIsNet)
            lines.Add($"Giá đã gồm thuế phí: {FlagOrEmpty(change.OldIsNet)} → {FlagOrEmpty(change.NewIsNet)} {cell}");
        return lines;
    }

    /// <summary>Hàm làm gì: dòng nhật ký THAO TÁC của một lần Áp dụng (R-04-01-47) — số ô tạo / cập nhật, nhóm, khoảng ngày của các ô đổi. Trả về: một dòng. Tác dụng phụ: không.</summary>
    /// <param name="created">Số ô tạo mới.</param>
    /// <param name="updated">Số ô cập nhật.</param>
    /// <param name="groupName">Tên nhóm nguồn khách.</param>
    /// <param name="from">Ngày nhỏ nhất của các ô đổi.</param>
    /// <param name="to">Ngày lớn nhất của các ô đổi.</param>
    /// <returns>Dòng nhật ký.</returns>
    public static string ApplySummary(int created, int updated, string groupName, DateTime from, DateTime to)
        => $"Áp dụng giá theo ngày: tạo mới {created} ô, cập nhật {updated} ô (nhóm {ChangeLogText.Quote(groupName)}, ngày {Range(from, to)})";

    /// <summary>Hàm làm gì: dòng nhật ký THAO TÁC của một lần Xoá giá (R-04-01-47). Trả về: một dòng. Tác dụng phụ: không.</summary>
    /// <param name="deleted">Số ô đã xoá.</param>
    /// <param name="groupName">Tên nhóm nguồn khách.</param>
    /// <param name="from">Ngày nhỏ nhất của các ô xoá.</param>
    /// <param name="to">Ngày lớn nhất của các ô xoá.</param>
    /// <returns>Dòng nhật ký.</returns>
    public static string DeleteSummary(int deleted, string groupName, DateTime from, DateTime to)
        => $"Xoá giá theo ngày: xoá {deleted} ô (nhóm {ChangeLogText.Quote(groupName)}, ngày {Range(from, to)})";

    /// <summary>Hàm làm gì: dòng nhật ký THAO TÁC của một lần Áp dụng sao chép (R-04-01-47). Trả về: một dòng. Tác dụng phụ: không.</summary>
    /// <param name="created">Số ô tạo mới.</param>
    /// <param name="updated">Số ô cập nhật.</param>
    /// <param name="skipped">Số ô bỏ qua.</param>
    /// <param name="sourceGroupName">Tên nhóm nguồn.</param>
    /// <param name="targetGroupName">Tên nhóm đích.</param>
    /// <param name="from">Ngày đầu khoảng đích.</param>
    /// <param name="to">Ngày cuối khoảng đích.</param>
    /// <returns>Dòng nhật ký.</returns>
    public static string CopySummary(int created, int updated, int skipped, string sourceGroupName, string targetGroupName, DateTime from, DateTime to)
        => $"Sao chép giá theo ngày: tạo mới {created} ô, cập nhật {updated} ô, bỏ qua {skipped} ô (từ nhóm {ChangeLogText.Quote(sourceGroupName)} sang nhóm {ChangeLogText.Quote(targetGroupName)}, ngày đích {Range(from, to)})";

    /// <summary>Hàm làm gì: khoảng ngày «dd/MM/yyyy - dd/MM/yyyy».</summary>
    private static string Range(DateTime from, DateTime to)
        => $"{DayPriceRules.DisplayDate(from)} - {DayPriceRules.DisplayDate(to)}";

    /// <summary>Hàm làm gì: giá thành chữ; trống ⇒ chữ «trống» chuẩn của lõi.</summary>
    private static string PriceOrEmpty(decimal? price)
        => price is { } value ? DayPriceRules.PriceText(value) : ChangeLogText.Empty;

    /// <summary>Hàm làm gì: cờ NET thành chữ Có / Không; trống ⇒ chữ «trống» chuẩn của lõi.</summary>
    private static string FlagOrEmpty(bool? flag)
        => flag is { } value ? ChangeLogText.FlagText(value, "Có", "Không") : ChangeLogText.Empty;
}
