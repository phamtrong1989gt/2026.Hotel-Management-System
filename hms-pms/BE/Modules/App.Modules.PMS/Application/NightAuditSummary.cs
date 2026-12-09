using System.Globalization;
using System.Text;
using App.Modules.PMS.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dựng và tách <c>NightAuditLog.CheckSummary</c> (R-11-02-43, R-11-04-14…16): các phần ngăn bằng <c>;</c>, sắp theo mã kiểm tăng dần rồi mức <c>R</c>, <c>W</c>, <c>H</c>; MỖI cặp (mã kiểm, mức) một phần
/// <c>mã kiểm:mức:số vướng:số vướng theo người:lý do</c> (tách tại BỐN dấu <c>:</c> đầu); NA-21 của hai module cùng mức gộp một phần; số theo người <c>u&lt;mã&gt;=số</c> sắp giảm dần, tối đa 5 người, phần còn lại <c>khac=số</c>,
/// trống khi không xác định người; lý do chỉ ở mức <c>R</c> (<c>;</c> → <c>,</c>, xuống dòng → dấu cách); KHÔNG ghi kiểm đạt, KHÔNG ghi mức Chặn.
/// </summary>
public static class NightAuditSummary
{
    private const int MaxUsers = 5;
    private const string OthersKey = "khac";

    private static readonly (NightAuditIssueLevel Level, char Code)[] Levels = [(NightAuditIssueLevel.ReasonWarning, 'R'), (NightAuditIssueLevel.Warning, 'W'), (NightAuditIssueLevel.HighWarning, 'H')];

    /// <summary>
    /// Hàm làm gì: dựng <c>CheckSummary</c> từ lần chạy có hiệu lực trong TX-08 và lý do đã nhận. Tham số: <paramref name="run"/> — lần chạy; <paramref name="reasons"/> — lý do theo mã kiểm (đã cắt).
    /// Trả về: chuỗi (rỗng khi không có cảnh báo). Tác dụng phụ: không.
    /// </summary>
    /// <param name="run">Lần chạy cổng.</param>
    /// <param name="reasons">Lý do theo mã kiểm.</param>
    /// <returns>Chuỗi tóm tắt.</returns>
    public static string Build(NightAuditGateRun run, IReadOnlyDictionary<string, string> reasons)
    {
        var parts = new List<string>();
        foreach (var group in run.Outcomes.GroupBy(x => x.Descriptor.CheckCode).OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            foreach (var (level, code) in Levels)
            {
                var counts = group.SelectMany(x => x.Result.ActorCounts).Where(x => x.Level == level).ToList();
                var total = counts.Sum(x => x.Count);
                if (total == 0)
                    continue;
                var reason = level == NightAuditIssueLevel.ReasonWarning && reasons.TryGetValue(group.Key, out var text) ? Sanitize(text) : string.Empty;
                parts.Add(string.Create(CultureInfo.InvariantCulture, $"{group.Key}:{code}:{total}:{Users(counts)}:{reason}"));
            }
        }

        return string.Join(";", parts);
    }

    /// <summary>Hàm làm gì: tổng số vướng của các phần mức <c>H</c> (= <c>HighWarningCount</c>, R-11-04-14). Tham số: <paramref name="summary"/> — chuỗi tóm tắt. Trả về: số (0 khi trống). Tác dụng phụ: không.</summary>
    /// <param name="summary">Chuỗi tóm tắt.</param>
    /// <returns>Số cảnh báo cao.</returns>
    public static int HighWarningCount(string? summary) => Parse(summary).Where(x => x.Parsed && x.Level == "H").Sum(x => x.IssueCount);

    /// <summary>
    /// Hàm làm gì: tách <c>CheckSummary</c> thành từng dòng (R-11-04-15). Phần không đọc được ⇒ <c>Parsed = false</c>, giữ nguyên văn ở <c>Raw</c>. Tham số: <paramref name="summary"/> — chuỗi tóm tắt.
    /// Trả về: các dòng (rỗng khi trống). Tác dụng phụ: không.
    /// </summary>
    /// <param name="summary">Chuỗi tóm tắt.</param>
    /// <returns>Các dòng đã tách.</returns>
    public static List<NightAuditSummaryLineDTO> Parse(string? summary)
    {
        var lines = new List<NightAuditSummaryLineDTO>();
        if (string.IsNullOrWhiteSpace(summary))
            return lines;
        foreach (var raw in summary.Split(';', StringSplitOptions.RemoveEmptyEntries))
            lines.Add(ParsePart(raw));
        return lines;
    }

    private static NightAuditSummaryLineDTO ParsePart(string raw)
    {
        var fields = raw.Split(':', 5);
        if (fields.Length != 5 || fields[0].Length == 0 || fields[1] is not ("R" or "W" or "H")
            || !int.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out var count))
            return new NightAuditSummaryLineDTO { Raw = raw, Parsed = false };

        var users = new List<NightAuditUserCountDTO>();
        foreach (var item in fields[3].Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = item.Split('=', 2);
            if (pair.Length != 2 || !int.TryParse(pair[1], NumberStyles.None, CultureInfo.InvariantCulture, out var n))
                return new NightAuditSummaryLineDTO { Raw = raw, Parsed = false };
            int? userId = pair[0].StartsWith('u') && int.TryParse(pair[0].AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : null;
            if (userId is null && pair[0] != OthersKey)
                return new NightAuditSummaryLineDTO { Raw = raw, Parsed = false };
            users.Add(new NightAuditUserCountDTO { Key = pair[0], UserId = userId, Count = n });
        }

        return new NightAuditSummaryLineDTO
        {
            CheckCode = fields[0], Level = fields[1], IssueCount = count, ByUser = users, Reason = fields[4].Length == 0 ? null : fields[4], Raw = raw, Parsed = true,
        };
    }

    private static string Users(IEnumerable<NightAuditActorCount> counts)
    {
        var known = counts.Where(x => x.UserId is not null)
            .GroupBy(x => x.UserId!.Value)
            .Select(g => (UserId: g.Key, Count: g.Sum(x => x.Count)))
            .OrderByDescending(x => x.Count).ThenBy(x => x.UserId)
            .ToList();
        if (known.Count == 0)
            return string.Empty;

        var unknown = counts.Where(x => x.UserId is null).Sum(x => x.Count);
        var top = known.Take(MaxUsers).Select(x => string.Create(CultureInfo.InvariantCulture, $"u{x.UserId}={x.Count}")).ToList();
        var others = known.Skip(MaxUsers).Sum(x => x.Count) + unknown;
        if (others > 0)
            top.Add(string.Create(CultureInfo.InvariantCulture, $"{OthersKey}={others}"));
        return string.Join(",", top);
    }

    private static string Sanitize(string reason)
    {
        var builder = new StringBuilder(reason.Length);
        foreach (var ch in reason)
            builder.Append(ch switch { ';' => ',', '\r' or '\n' => ' ', _ => ch });
        return builder.ToString();
    }
}
