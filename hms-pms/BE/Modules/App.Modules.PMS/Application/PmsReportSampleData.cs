using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dữ liệu MẪU (bịa, không phải của khách) cho màn «Thiết kế mẫu» của báo cáo hệ thống. Dòng mẫu được ĐIỀN ĐỦ MỌI THUỘC TÍNH (<see cref="Row{T}"/>) rồi chạy qua CHÍNH hàm dựng chứng từ của báo cáo thật,
/// nên mọi cột của <c>export.json</c> đều có số liệu (cột trống ở mọi dòng bị bộ dựng bảng bỏ — mẫu thiếu cột thì bố cục riêng vĩnh viễn thiếu cột đó) và nhãn thông tin, tên bảng, dòng Tổng, ghi chú đúng như khi xem.
/// </summary>
internal static class PmsReportSampleData
{
    private static readonly ConcurrentDictionary<string, IReadOnlyList<ReportField>> FieldCache = new(StringComparer.Ordinal);

    /// <summary>Ngày hệ thống của dữ liệu mẫu.</summary>
    internal static readonly DateTime SystemDate = new(2026, 1, 3);

    /// <summary>«Số liệu lúc» của dữ liệu mẫu.</summary>
    internal static readonly DateTime DataAt = new(2026, 1, 4, 8, 0, 0, DateTimeKind.Unspecified);

    /// <summary>Tên người thực hiện của dữ liệu mẫu.</summary>
    internal const string UserName = "Nguyễn Văn Mẫu";

    /// <summary>Khoảng ngày của dòng «Điều kiện lọc» mẫu.</summary>
    internal const string Period = "Từ 01/01/2026 đến 03/01/2026";

    /// <summary>
    /// Cột của một báo cáo theo <c>Export/{folder}/export.json</c> — CÙNG tệp với Excel và PDF (<c>PmsReportPrinter.Fields</c> đọc qua dịch vụ xuất; ở đây đọc thẳng từ thư mục chạy vì màn thiết kế
    /// dựng dữ liệu mẫu không có dịch vụ đó). MỘT nguồn nên đổi cột ở <c>export.json</c> thì mẫu đổi theo, không có bản chép để lệch.
    /// </summary>
    /// <param name="folder">Thư mục cấu hình, vd <c>RevenueReport/Adr</c>.</param>
    /// <returns>Cột in.</returns>
    internal static IReadOnlyList<ReportField> Fields(string folder) => FieldCache.GetOrAdd(folder, ReadFields);

    [ThreadStatic]
    private static bool _sparse;

    /// <summary>
    /// Trong phạm vi này dòng mẫu là dòng THƯA: thuộc tính khai «có thể trống» (số / ngày <c>?</c>, chữ <c>?</c>) bỏ trống và cờ là «không» — như số liệu thật khi cột đó trống ở mọi dòng.
    /// Bài kiểm dùng để chứng minh chứng từ thật thưa nhất vẫn khớp mẫu (bộ dựng bảng bỏ các cột trống, cột giữ lại phải đúng vị trí gốc).
    /// </summary>
    /// <returns>Phạm vi; giải phóng để trở lại dòng đầy đủ.</returns>
    internal static IDisposable Sparse()
    {
        _sparse = true;
        return new SparseScope();
    }

    /// <summary>Dòng mẫu thứ <paramref name="index"/> (từ 0) với MỌI thuộc tính công khai có giá trị: số, chữ, ngày, cờ; danh sách và đối tượng lồng để người gọi tự đặt.</summary>
    /// <typeparam name="T">Kiểu dòng.</typeparam>
    /// <param name="index">Thứ tự dòng.</param>
    /// <returns>Dòng mẫu.</returns>
    internal static T Row<T>(int index = 0) where T : new()
    {
        var row = new T();
        var nullability = new NullabilityInfoContext();
        foreach (var property in typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.SetMethod is not { IsPublic: true }) continue;
            if (_sparse && (Nullable.GetUnderlyingType(property.PropertyType) is not null || nullability.Create(property).WriteState == NullabilityState.Nullable)) continue;
            if (ValueOf(property, index) is { } value) property.SetValue(row, _sparse && value is true ? false : value);
        }

        return row;
    }

    private sealed class SparseScope : IDisposable
    {
        public void Dispose() => _sparse = false;
    }

    /// <summary>Các dòng mẫu 0…count-1.</summary>
    /// <typeparam name="T">Kiểu dòng.</typeparam>
    /// <param name="count">Số dòng.</param>
    /// <returns>Danh sách dòng.</returns>
    internal static List<T> Rows<T>(int count = 3) where T : new() => [.. Enumerable.Range(0, count).Select(i => Row<T>(i))];

    /// <summary>Dòng Tổng mẫu: như dòng mẫu nhưng nhãn đặt là <paramref name="label"/>.</summary>
    /// <typeparam name="T">Kiểu dòng.</typeparam>
    /// <param name="label">Nhãn dòng Tổng (thuộc tính <c>Label</c> hoặc <paramref name="labelProperty"/>).</param>
    /// <param name="labelProperty">Tên thuộc tính nhãn.</param>
    /// <returns>Dòng Tổng.</returns>
    internal static T Total<T>(string label = "Tổng", string labelProperty = "Label") where T : new()
    {
        var row = Row<T>(3);
        typeof(T).GetProperty(labelProperty)?.SetValue(row, label);
        return row;
    }

    private static object? ValueOf(PropertyInfo property, int index)
    {
        var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
        var n = index + 1;
        if (type == typeof(string)) return $"Mẫu {n}";
        if (type == typeof(bool)) return true;
        if (type == typeof(DateTime)) return new DateTime(2026, 1, Math.Min(n, 28), 14, 0, 0, DateTimeKind.Unspecified);
        if (type.IsEnum) return Enum.GetValues(type).GetValue(0);
        if (type == typeof(decimal)) return Amount(property.Name, n);
        if (type == typeof(double)) return (double)Amount(property.Name, n);
        if (type == typeof(int)) return 5 * n;
        if (type == typeof(long)) return 5L * n;
        if (type == typeof(short)) return (short)n;
        if (type == typeof(byte)) return (byte)n;
        return null;
    }

    /// <summary>Số tiền mẫu: tỷ lệ nhỏ, số lượng vừa, tiền lớn — để dòng mẫu trông giống báo cáo thật.</summary>
    private static decimal Amount(string name, int n)
    {
        if (name.Contains("Percent", StringComparison.Ordinal)) return 25m * n;
        if (name.Contains("Quantity", StringComparison.Ordinal) || name.Contains("Average", StringComparison.Ordinal)) return 2m * n;
        if (name is "Opening" or "Import" or "Export" or "Adjustment" or "Closing" || name.Contains("Inventory", StringComparison.Ordinal)) return 100m * n;
        return 1_000_000m * n;
    }

    private static IReadOnlyList<ReportField> ReadFields(string folder)
    {
        var relative = Path.Combine(["Export", .. folder.Split('/'), "export.json"]);
        foreach (var root in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            var path = Path.Combine(root, relative);
            if (!File.Exists(path)) continue;

            using var json = JsonDocument.Parse(File.ReadAllText(path));
            return [.. json.RootElement.GetProperty("Columns").EnumerateArray().Select(column => new ReportField(
                column.TryGetProperty("Header", out var header) ? header.GetString() ?? string.Empty : string.Empty,
                column.TryGetProperty("PropertyName", out var property) ? property.GetString() ?? string.Empty : string.Empty,
                column.TryGetProperty("Format", out var format) ? format.GetString() : null))];
        }

        throw new InvalidOperationException($"Thiếu cấu hình cột Export/{folder}/export.json cho dữ liệu mẫu của mẫu in.");
    }
}
