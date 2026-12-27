using System.Text.Json;

namespace App.Modules.PMS.Application;

/// <summary>Luật thuần của chốt «CSDL đã đủ script» (A-237 · K5-5): script cần có = dòng <c>db: app</c> loại <c>install</c> / <c>schema</c> của <c>install-order.json</c> (cùng tập với <c>kiem-thieu-script.sql</c>).</summary>
public static class SchemaScriptRules
{
    private const string ResourceName = "App.Modules.PMS.install-order.json";

    /// <summary>Hàm làm gì: đọc bảng kê nhúng trong assembly. Trả về: tên tệp phải có trong sổ. Tác dụng phụ: không.</summary>
    public static IReadOnlyList<string> RequiredScripts()
    {
        using var stream = typeof(SchemaScriptRules).Assembly.GetManifestResourceStream(ResourceName)
                           ?? throw new InvalidOperationException("Bản dựng thiếu bảng kê script SQL.");
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }

    /// <summary>Hàm làm gì: lọc bảng kê JSON lấy script CSDL nghiệp vụ phải chạy. Tác dụng phụ: không.</summary>
    public static IReadOnlyList<string> Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty("scripts").EnumerateArray()
            .Where(x => x.GetProperty("db").GetString() == "app" && x.GetProperty("use").GetString() is "install" or "schema")
            .Select(x => x.GetProperty("file").GetString()!)
            .ToList();
    }

    /// <summary>Hàm làm gì: script cần có mà sổ chưa ghi (không phân biệt hoa thường, như CSDL), xếp theo tên. Tác dụng phụ: không.</summary>
    public static IReadOnlyList<string> Missing(IEnumerable<string> required, IEnumerable<string> recorded)
    {
        var done = recorded.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return required.Where(x => !done.Contains(x)).Order(StringComparer.Ordinal).ToList();
    }

    /// <summary>Hàm làm gì: có chặn khởi động không — khoá cấu hình thắng; không khai hoặc giá trị lạ thì theo môi trường. Tác dụng phụ: không.</summary>
    public static bool Blocks(string? mode, bool isProduction) => mode?.Trim().ToUpperInvariant() switch
    {
        "BLOCK" => true,
        "WARN" => false,
        _ => isProduction,
    };

    /// <summary>Hàm làm gì: câu báo liệt kê đủ tên tệp còn thiếu. Tác dụng phụ: không.</summary>
    public static string MissingMessage(IReadOnlyList<string> missing)
        => $"CSDL nghiệp vụ còn thiếu {missing.Count} script của bản phần mềm này: {string.Join(", ", missing)}. Chạy các tệp đó ở scripts/sql rồi soát lại bằng kiem-thieu-script.sql.";
}
