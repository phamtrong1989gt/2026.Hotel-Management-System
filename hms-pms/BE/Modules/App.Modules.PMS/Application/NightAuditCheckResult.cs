namespace App.Modules.PMS.Application;

/// <summary>
/// Kết quả MỘT kiểm (R-11-02-9, R-08-09-45): tối đa <see cref="MaxDetailRows"/> dòng vướng chi tiết, tổng số vướng THẬT theo mức và theo người (kể cả vướng ngoài dòng chi tiết — R-11-02-8), và (chỉ NA-34) bốn số niêm phong của ngày D.
/// Dựng bằng <see cref="Pass"/> hoặc <see cref="From"/>; kiểm KHÔNG tự cắt danh sách.
/// </summary>
public sealed class NightAuditCheckResult
{
    /// <summary>Số dòng vướng chi tiết tối đa mỗi kiểm (R-11-02-8, R-11-03-12).</summary>
    public const int MaxDetailRows = 200;

    /// <summary>Số người tối đa của bảng đếm theo người mỗi kiểm (R-11-02-27).</summary>
    public const int MaxActors = 20;

    /// <summary>Dòng vướng chi tiết (≤ <see cref="MaxDetailRows"/>).</summary>
    public IReadOnlyList<NightAuditIssue> Issues { get; private init; } = [];

    /// <summary>Số vướng theo (mức, người) — tổng thật.</summary>
    public IReadOnlyList<NightAuditActorCount> ActorCounts { get; private init; } = [];

    /// <summary>Bốn số niêm phong của ngày D (chỉ NA-34 trả); trống ở mọi kiểm khác.</summary>
    public NightAuditSeal? Seal { get; private init; }

    /// <summary>Tổng số vướng thật của kiểm.</summary>
    public int Total => ActorCounts.Sum(x => x.Count);

    /// <summary>Hàm làm gì: tổng số vướng của một mức. Tham số: <paramref name="level"/> — mức. Trả về: số vướng. Tác dụng phụ: không.</summary>
    /// <param name="level">Mức.</param>
    /// <returns>Số vướng của mức.</returns>
    public int CountOf(NightAuditIssueLevel level) => ActorCounts.Where(x => x.Level == level).Sum(x => x.Count);

    /// <summary>Hàm làm gì: kết quả ĐẠT (không vướng). Tham số: <paramref name="seal"/> — niêm phong (chỉ NA-34). Trả về: kết quả. Tác dụng phụ: không.</summary>
    /// <param name="seal">Niêm phong hoặc null.</param>
    /// <returns>Kết quả đạt.</returns>
    public static NightAuditCheckResult Pass(NightAuditSeal? seal = null) => new() { Seal = seal };

    /// <summary>
    /// Hàm làm gì: dựng kết quả từ TOÀN BỘ vướng của kiểm — đếm thật theo (mức, người) rồi giữ <see cref="MaxDetailRows"/> dòng đầu (theo thứ tự kiểm trả). Tham số: <paramref name="issues"/> — mọi vướng; <paramref name="seal"/> — niêm phong (chỉ NA-34).
    /// Trả về: kết quả. Tác dụng phụ: không.
    /// </summary>
    /// <param name="issues">Mọi vướng.</param>
    /// <param name="seal">Niêm phong hoặc null.</param>
    /// <returns>Kết quả.</returns>
    public static NightAuditCheckResult From(IEnumerable<NightAuditIssue> issues, NightAuditSeal? seal = null)
    {
        var all = issues.ToList();
        // R-11-02-27: bảng đếm theo người tối đa MaxActors người (nhiều vướng nhất); người còn lại gộp vào dòng «không xác định người» của cùng mức — TỔNG giữ đúng.
        var byActor = all.GroupBy(x => (x.Level, x.ActorUser)).Select(g => new NightAuditActorCount(g.Key.Level, g.Key.ActorUser, g.Count())).ToList();
        var keep = byActor.Where(x => x.UserId is not null).GroupBy(x => x.UserId!.Value)
            .OrderByDescending(g => g.Sum(x => x.Count)).ThenBy(g => g.Key).Take(MaxActors).Select(g => g.Key).ToHashSet();
        var counts = byActor.Where(x => x.UserId is { } user && keep.Contains(user)).ToList();
        counts.AddRange(byActor.Where(x => x.UserId is not { } user || !keep.Contains(user))
            .GroupBy(x => x.Level).Select(g => new NightAuditActorCount(g.Key, null, g.Sum(x => x.Count))));
        return new NightAuditCheckResult { Issues = all.Take(MaxDetailRows).ToList(), ActorCounts = counts, Seal = seal };
    }
}
