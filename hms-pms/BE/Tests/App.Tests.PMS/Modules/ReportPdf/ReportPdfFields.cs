using System.Text.Json;
using PTCore.Modules.Reporting.Application;

namespace App.Tests.PMS.Modules.ReportPdf;

/// <summary>Cột của bản PDF đọc từ <c>export.json</c> THẬT (bản chép cạnh tệp chạy test), đúng như <c>PmsReportPrinter.Fields</c>.</summary>
internal static class ReportPdfFields
{
    public static IReadOnlyList<ReportField> Load(string folder)
    {
        var path = Path.Combine([AppContext.BaseDirectory, "Export", .. folder.Split('/'), "export.json"]);
        using var json = JsonDocument.Parse(File.ReadAllText(path));
        return [.. json.RootElement.GetProperty("Columns").EnumerateArray().Select(column => new ReportField(
            column.GetProperty("Header").GetString()!,
            column.GetProperty("PropertyName").GetString()!,
            column.TryGetProperty("Format", out var format) ? format.GetString() : null))];
    }

    /// <summary>Kiểm hình chung của một chứng từ: có bảng, mỗi dòng đủ ô, không ô nào in tên kiểu dữ liệu.</summary>
    public static void AssertWellFormed(ReportDocument document)
    {
        document.Tables.Should().NotBeEmpty();
        foreach (var table in document.Tables)
        {
            table.Columns.Should().NotBeEmpty();
            table.Rows.Should().OnlyContain(row => row.Cells.Count == table.Columns.Count);
            table.Rows.SelectMany(row => row.Cells).Should().NotContain(cell => cell.Contains("System.") || cell.Contains("App.Modules"));
        }
    }
}
