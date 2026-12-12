namespace App.Modules.PMS.Application.DTO;

/// <summary>Màn Đóng ngày / hộp xác nhận (GET PreviewClose; F-11-02 M1 / M2; R-11-02-6…20): ngày D, C, D + 1, tổng quan, bảng Kết quả kiểm, trang đầu bảng Vướng, các mã kiểm cần lý do.</summary>
public class NightAuditClosePreviewDTO
{
    /// <summary>Mã lượt xem trước (bản lưu tạm).</summary>
    public string PreviewRunId { get; set; } = string.Empty;

    /// <summary>Khách sạn.</summary>
    public int HotelId { get; set; }

    /// <summary>Mã khách sạn.</summary>
    public string HotelCode { get; set; } = string.Empty;

    /// <summary>Tên khách sạn.</summary>
    public string HotelName { get; set; } = string.Empty;

    /// <summary>Khách sạn có dòng <c>TimeSystem</c>.</summary>
    public bool HasBusinessDate { get; set; }

    /// <summary>Ngày hệ thống D.</summary>
    public DateTime? BusinessDate { get; set; }

    /// <summary>Ngày đồng hồ C (UTC+7).</summary>
    public DateTime ClockDate { get; set; }

    /// <summary>Ngày sau khi đóng D + 1.</summary>
    public DateTime? NextDate { get; set; }

    /// <summary>CF-30 (cho dòng nhắc «Khách sạn này không cho mở lại ngày» khi bằng 0 — UI-11-02-7).</summary>
    public int? ReopenDayWithinHours { get; set; }

    /// <summary>Số dòng kết quả kiểm (K).</summary>
    public int CheckCount { get; set; }

    /// <summary>Số vướng Chặn.</summary>
    public int BlockCount { get; set; }

    /// <summary>Số vướng Cảnh báo cao.</summary>
    public int HighWarningCount { get; set; }

    /// <summary>Số vướng Cảnh báo cần lý do.</summary>
    public int ReasonWarningCount { get; set; }

    /// <summary>Số vướng Cảnh báo.</summary>
    public int WarningCount { get; set; }

    /// <summary>Tổng số vướng mọi mức.</summary>
    public int TotalIssueCount { get; set; }

    /// <summary>Tổng thời gian chạy (ms).</summary>
    public long DurationMs { get; set; }

    /// <summary>Mã dòng nhật ký đóng / mở / sửa ngày mới nhất lúc xem — màn đưa vào dấu nội dung của lệnh Đóng ngày để lần đóng SAU một Mở lại ngày không bị coi là gửi lại lần đóng trước.</summary>
    public int? LatestLogId { get; set; }

    /// <summary>Không còn vướng Chặn và có ngày hệ thống.</summary>
    public bool CanClose { get; set; }

    /// <summary>Câu của dải trạng thái (R-11-02-15) hoặc «Khách sạn chưa có ngày hệ thống».</summary>
    public string? Message { get; set; }

    /// <summary>Mã kiểm có vướng mức Cảnh báo cần lý do (mỗi mã một ô Lý do — R-11-02-28).</summary>
    public List<string> ReasonCheckCodes { get; set; } = [];

    /// <summary>Bảng Kết quả kiểm (nhóm module có Chặn trước).</summary>
    public List<NightAuditCheckRowDTO> Checks { get; set; } = [];

    /// <summary>Trang đầu bảng Vướng (theo bộ lọc của truy vấn).</summary>
    public List<NightAuditIssueDTO> Issues { get; set; } = [];

    /// <summary>Tổng số dòng chi tiết khớp bộ lọc.</summary>
    public int IssueTotal { get; set; }
}
