namespace App.Modules.PMS.Application.DTO;

/// <summary>Màn Mở lại ngày (GET PreviewReopen; F-11-03 M1; R-11-03-4…8, 11…14): ngày hệ thống, ngày được mở lại, hạn CF-30, <see cref="ExpectedLogId"/>, kết quả GATE-06.</summary>
public class NightAuditReopenPreviewDTO
{
    /// <summary>Hạn: không giới hạn (CF-30 trống).</summary>
    public const string DeadlineUnlimited = "UNLIMITED";

    /// <summary>Hạn: không cho mở lại (CF-30 = 0).</summary>
    public const string DeadlineNotAllowed = "NOT_ALLOWED";

    /// <summary>Hạn: còn hạn.</summary>
    public const string DeadlineOpen = "OPEN";

    /// <summary>Hạn: quá hạn.</summary>
    public const string DeadlineExpired = "EXPIRED";

    /// <summary>Hạn: trống (dòng mới nhất không phải Close).</summary>
    public const string DeadlineNone = "NONE";

    /// <summary>Mã lượt xem trước.</summary>
    public string PreviewRunId { get; set; } = string.Empty;

    /// <summary>Khách sạn.</summary>
    public int HotelId { get; set; }

    /// <summary>Mã khách sạn.</summary>
    public string HotelCode { get; set; } = string.Empty;

    /// <summary>Tên khách sạn.</summary>
    public string HotelName { get; set; } = string.Empty;

    /// <summary>Khách sạn có dòng <c>TimeSystem</c>.</summary>
    public bool HasBusinessDate { get; set; }

    /// <summary>Ngày hệ thống hiện tại.</summary>
    public DateTime? BusinessDate { get; set; }

    /// <summary>Ngày được mở lại (Date của dòng Close mới nhất); trống khi dòng mới nhất không phải Close.</summary>
    public DateTime? ReopenDate { get; set; }

    /// <summary>Id dòng nhật ký mới nhất (gửi lại ở lệnh).</summary>
    public int? ExpectedLogId { get; set; }

    /// <summary>Dòng mới nhất là Close.</summary>
    public bool LatestIsClose { get; set; }

    /// <summary>Giờ đóng của dòng Close mới nhất.</summary>
    public DateTime? ClosedAt { get; set; }

    /// <summary>CF-30 đọc lúc xem.</summary>
    public int? ReopenDayWithinHours { get; set; }

    /// <summary>Hạn mở lại (khi CF-30 &gt; 0).</summary>
    public DateTime? Deadline { get; set; }

    /// <summary><see cref="DeadlineUnlimited"/> · <see cref="DeadlineNotAllowed"/> · <see cref="DeadlineOpen"/> · <see cref="DeadlineExpired"/> · <see cref="DeadlineNone"/>.</summary>
    public string DeadlineState { get; set; } = DeadlineNone;

    /// <summary>Tổng số vướng.</summary>
    public int TotalIssueCount { get; set; }

    /// <summary>Số vướng mức Chặn (A-134: chỉ mức này khoá Mở lại ngày; cảnh báo hiển thị nhưng không tính vào câu «còn [n] vướng»).</summary>
    public int BlockCount { get; set; }

    /// <summary>Tổng thời gian chạy (ms).</summary>
    public long DurationMs { get; set; }

    /// <summary>Mở lại được (đủ điều kiện, không vướng).</summary>
    public bool CanReopen { get; set; }

    /// <summary>Câu của dải trạng thái.</summary>
    public string? Message { get; set; }

    /// <summary>Bảng Kết quả kiểm.</summary>
    public List<NightAuditCheckRowDTO> Checks { get; set; } = [];

    /// <summary>Trang đầu bảng Vướng.</summary>
    public List<NightAuditIssueDTO> Issues { get; set; } = [];

    /// <summary>Tổng số dòng chi tiết khớp bộ lọc.</summary>
    public int IssueTotal { get; set; }
}
