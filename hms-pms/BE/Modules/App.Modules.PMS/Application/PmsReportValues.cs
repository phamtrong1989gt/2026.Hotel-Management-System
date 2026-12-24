using System.Globalization;

namespace App.Modules.PMS.Application;

/// <summary>Đọc giá trị ô lọc (đã qua kiểm của module «Báo cáo») ra kiểu của lệnh In. Mã không phải số thành -1 để đường nghiệp vụ trả «không tìm thấy».</summary>
public sealed class PmsReportValues(IReadOnlyDictionary<string, string> values)
{
    /// <summary>Chữ; trống ⇒ null.</summary>
    public string? Text(string name) => values.GetValueOrDefault(name);

    /// <summary>Ô đánh dấu.</summary>
    public bool Flag(string name) => Text(name) == "true";

    /// <summary>Số nguyên của ô chọn; trống ⇒ 0.</summary>
    public int Number(string name) => OptionalNumber(name) ?? 0;

    /// <summary>Số nguyên; trống ⇒ null.</summary>
    public int? OptionalNumber(string name) => Text(name) is { } text ? Id(text) : null;

    /// <summary>Danh sách mã của ô chọn nhiều.</summary>
    public List<int> Ids(string name) => Text(name) is { } text ? [.. text.Split(',').Select(Id)] : [];

    /// <summary>Ngày <c>yyyy-MM-dd</c>.</summary>
    public DateTime? Date(string name) => Text(name) is { } text ? Day(text) : null;

    /// <summary>Khoảng ngày <c>yyyy-MM-dd,yyyy-MM-dd</c>.</summary>
    public (DateTime? From, DateTime? To) Range(string name)
        => Text(name)?.Split(',') is [var from, var to] ? (Day(from), Day(to)) : (null, null);

    private static int Id(string text) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : -1;

    private static DateTime? Day(string text)
        => DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day : null;
}
