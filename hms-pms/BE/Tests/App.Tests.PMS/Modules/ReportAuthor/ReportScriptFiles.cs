using System.Text.RegularExpressions;

namespace App.Tests.PMS.Modules.ReportAuthor;

/// <summary>Đọc script SQL / tài liệu của báo cáo tự tạo từ repo phần mềm và bóc chú thích để kiểm bằng chữ (không cần CSDL).</summary>
internal static partial class ReportScriptFiles
{
    /// <summary>Nội dung một script trong <c>scripts/sql</c>.</summary>
    /// <param name="fileName">Tên tệp.</param>
    /// <returns>Văn bản script.</returns>
    public static string Sql(string fileName) => File.ReadAllText(Path.Combine(RepoPaths.Sql, fileName));

    /// <summary>Nội dung <c>docs/bao-cao-tu-tao.md</c>.</summary>
    /// <returns>Văn bản tài liệu.</returns>
    public static string Doc() => File.ReadAllText(Path.Combine(RepoPaths.Root, "docs", "bao-cao-tu-tao.md"));

    /// <summary>Bỏ chú thích khối <c>/* … */</c> và chú thích dòng <c>-- …</c> (script của báo cáo không có <c>--</c> trong chuỗi).</summary>
    /// <param name="sql">Văn bản script.</param>
    /// <returns>Phần mã còn lại.</returns>
    public static string StripComments(string sql) => LineComment().Replace(BlockComment().Replace(sql, string.Empty), string.Empty);

    /// <summary>Bỏ mọi chuỗi ký tự <c>N'…'</c> / <c>'…'</c> (kể cả nháy kép hoá <c>''</c>) — để kiểm câu lệnh thật, không phải chữ trong thông báo lỗi.</summary>
    /// <param name="sql">Văn bản script đã bỏ chú thích.</param>
    /// <returns>Mã không còn chuỗi.</returns>
    public static string StripStrings(string sql) => StringLiteral().Replace(sql, "''");

    /// <summary>Các bộ giá trị của một lệnh <c>INSERT @Bảng (…) VALUES (…), (…);</c> — mỗi dòng là mảng ô đã cắt khoảng trắng (chuỗi giữ nguyên dạng <c>N'…'</c>).</summary>
    /// <param name="code">Mã script đã bỏ chú thích (<see cref="StripComments"/>).</param>
    /// <param name="insertPrefix">Phần đầu lệnh, vd <c>INSERT @Act</c>.</param>
    /// <returns>Từng bộ giá trị theo thứ tự trong script.</returns>
    public static IEnumerable<string[]> InsertRows(string code, string insertPrefix)
    {
        // Chuỗi có thể chứa «;» và «(» — nên bước tìm dấu «;» kết thúc lệnh phải bỏ qua nội dung trong nháy.
        var statement = Regex.Match(code, Regex.Escape(insertPrefix) + @"\s*\([^)]*\)\s*VALUES(?<v>(?:N?'(?:[^']|'')*'|[^;'])*);", RegexOptions.Singleline);
        if (!statement.Success)
        {
            throw new InvalidOperationException($"Script không có lệnh {insertPrefix}.");
        }

        foreach (System.Text.RegularExpressions.Match tuple in Tuple().Matches(statement.Groups["v"].Value))
        {
            yield return Cell().Matches(tuple.Groups["t"].Value).Select(m => m.Value.Trim()).ToArray();
        }
    }

    /// <summary>Một bộ <c>( … )</c> — nháy đơn có thể chứa ngoặc nên khớp theo chuỗi trước.</summary>
    [GeneratedRegex(@"\((?<t>(?:N?'(?:[^']|'')*'|[^()'])*)\)")]
    private static partial Regex Tuple();

    /// <summary>Một ô: chuỗi <c>N'…'</c> / <c>'…'</c> hoặc số / từ khoá trần, ngăn cách bởi dấu phẩy.</summary>
    [GeneratedRegex(@"N?'(?:[^']|'')*'|[^,\s][^,]*?(?=\s*(?:,|$))")]
    private static partial Regex Cell();

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex BlockComment();

    [GeneratedRegex(@"--[^\r\n]*")]
    private static partial Regex LineComment();

    [GeneratedRegex(@"N?'(?:[^']|'')*'")]
    private static partial Regex StringLiteral();
}
