using App.Modules.PMS.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bản lưu tạm của MỘT lượt rà soát (R-11-06-24, 25; OQ-M11-022 theo A-135): khoảng + bộ lọc, các ngày, mọi dòng kết quả, mọi dòng vướng chi tiết (≤ 200 mỗi kiểm mỗi ngày) và bảng đếm theo người —
/// đổi trang / lọc / xuất đọc cùng một kết quả. KHÔNG là bảng nghiệp vụ, không nhật ký.
/// </summary>
public sealed class NightAuditScanSnapshot
{
    /// <summary>Mã lượt.</summary>
    public string ScanRunId { get; set; } = string.Empty;

    /// <summary>Khách sạn (đối chiếu khi đọc — IDOR).</summary>
    public int HotelId { get; set; }

    /// <summary>Người chạy.</summary>
    public int UserId { get; set; }

    /// <summary>DONE · INTERRUPTED.</summary>
    public string Status { get; set; } = NightAuditScanRules.StatusDone;

    /// <summary>Từ ngày.</summary>
    public DateTime FromDate { get; set; }

    /// <summary>Đến ngày.</summary>
    public DateTime ToDate { get; set; }

    /// <summary>Bộ lọc module.</summary>
    public string? Module { get; set; }

    /// <summary>Bộ lọc mã kiểm.</summary>
    public string? CheckCode { get; set; }

    /// <summary>Lúc bấm chạy.</summary>
    public DateTime StartedAt { get; set; }

    /// <summary>Lúc xong.</summary>
    public DateTime FinishedAt { get; set; }

    /// <summary>Thời gian chạy (ms).</summary>
    public long DurationMs { get; set; }

    /// <summary>Các ngày.</summary>
    public List<NightAuditScanDayDTO> Days { get; set; } = [];

    /// <summary>Dòng kết quả.</summary>
    public List<NightAuditScanRowDTO> Rows { get; set; } = [];

    /// <summary>Dòng vướng chi tiết.</summary>
    public List<NightAuditScanIssueDTO> Issues { get; set; } = [];

    /// <summary>Đếm theo (ngày, kiểm, người) — tổng thật (R-11-06-18).</summary>
    public List<NightAuditScanActorRow> Actors { get; set; } = [];
}
