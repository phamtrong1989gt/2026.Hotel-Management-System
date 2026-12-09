namespace App.Modules.PMS.Application;

/// <summary>Kết quả MỘT lần chạy cổng GATE-05 / GATE-06 (R-11-02-9): mọi dòng Kết quả kiểm, tổng thời gian, cờ đã dừng ở vướng Chặn đầu tiên (TX-08, R-11-02-38) và niêm phong của NA-34 (nếu có).</summary>
public sealed class NightAuditGateRun
{
    /// <summary>Các dòng kết quả theo thứ tự chạy.</summary>
    public required IReadOnlyList<NightAuditCheckOutcome> Outcomes { get; init; }

    /// <summary>Thời gian chạy cả lần (ms).</summary>
    public long DurationMs { get; init; }

    /// <summary>Đã dừng ở vướng Chặn đầu tiên (chế độ TX-08).</summary>
    public bool StoppedAtBlock { get; init; }

    /// <summary>Số dòng kết quả (K — R-11-02-9).</summary>
    public int CheckCount => Outcomes.Count;

    /// <summary>Bốn số niêm phong của ngày D (NA-34), hoặc null khi chưa có kiểm trả.</summary>
    public NightAuditSeal? Seal => Outcomes.Select(x => x.Result.Seal).FirstOrDefault(x => x is not null);

    /// <summary>Hàm làm gì: tổng số vướng của một mức trên mọi kiểm. Tham số: <paramref name="level"/> — mức. Trả về: số vướng. Tác dụng phụ: không.</summary>
    /// <param name="level">Mức.</param>
    /// <returns>Số vướng.</returns>
    public int CountOf(NightAuditIssueLevel level) => Outcomes.Sum(x => x.Result.CountOf(level));

    /// <summary>Tổng số vướng mọi mức (R-11-02-8).</summary>
    public int TotalIssues => Outcomes.Sum(x => x.Result.Total);

    /// <summary>Có vướng mức Chặn (kể cả lỗi / quá hạn).</summary>
    public bool HasBlock => CountOf(NightAuditIssueLevel.Block) > 0;

    /// <summary>Các mã kiểm có vướng mức Cảnh báo cần lý do (sắp tăng dần; NA-21 của hai module là MỘT mã — R-11-02-28).</summary>
    public IReadOnlyList<string> ReasonCheckCodes => Outcomes.Where(x => x.Result.CountOf(NightAuditIssueLevel.ReasonWarning) > 0)
        .Select(x => x.Descriptor.CheckCode).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
}
