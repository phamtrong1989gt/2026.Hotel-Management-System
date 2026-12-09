namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Màn Sửa ngày hệ thống (F-11-05 M1) + hộp xác nhận (M2): D, C, L, khoảng chọn được (&gt; L, ≤ C + 1), <c>ExpectedLogId</c>, kết quả ba điều kiện của N và GATE-06 xem trước với
/// <c>FromDate</c> = min(N, D) (R-11-05-4…11, 17; A-135).
/// </summary>
public class NightAuditSetDatePreviewDTO
{
    /// <summary>Mã lượt xem trước (trống khi chưa chạy cổng).</summary>
    public string PreviewRunId { get; set; } = string.Empty;

    /// <summary>Khách sạn.</summary>
    public int HotelId { get; set; }

    /// <summary>Mã khách sạn.</summary>
    public string HotelCode { get; set; } = string.Empty;

    /// <summary>Tên khách sạn.</summary>
    public string HotelName { get; set; } = string.Empty;

    /// <summary>Đã có dòng ngày hệ thống (R-11-05-4).</summary>
    public bool HasBusinessDate { get; set; }

    /// <summary>Ngày hệ thống hiện tại D.</summary>
    public DateTime? BusinessDate { get; set; }

    /// <summary>Ngày đồng hồ C (UTC+7).</summary>
    public DateTime ClockDate { get; set; }

    /// <summary>Ngày lớn nhất chọn được (C + 1, R-11-05-6).</summary>
    public DateTime MaxDate { get; set; }

    /// <summary>Ngày đóng gần nhất L (Date của dòng Close mới nhất; trống nếu chưa có — R-11-05-7).</summary>
    public DateTime? LastClosedDate { get; set; }

    /// <summary>Id dòng nhật ký mới nhất (trống khi chưa có — R-11-05-19).</summary>
    public int? ExpectedLogId { get; set; }

    /// <summary>Ngày mới N đang xem (trống khi chưa chọn).</summary>
    public DateTime? NewDate { get; set; }

    /// <summary>FromDate = min(N, D) của GATE-06 (R-11-05-10).</summary>
    public DateTime? FromDate { get; set; }

    /// <summary>Mã vi phạm điều kiện của N (NEW_DATE_SAME · NEW_DATE_TOO_LATE · NEW_DATE_BEFORE_CLOSE) hoặc trống.</summary>
    public string? DateErrorCode { get; set; }

    /// <summary>Câu vi phạm điều kiện của N (R-11-05-5…7) hoặc trống.</summary>
    public string? DateErrorMessage { get; set; }

    /// <summary>Số kiểm đã chạy.</summary>
    public int CheckCount { get; set; }

    /// <summary>Tổng số vướng thật (kể cả ngoài 200 dòng chi tiết — R-11-05-11).</summary>
    public int TotalIssueCount { get; set; }

    /// <summary>Số vướng mức Chặn (chỉ mức này khoá Sửa ngày — R-11-05-11, A-134).</summary>
    public int BlockCount { get; set; }

    /// <summary>Thời gian chạy cổng (ms).</summary>
    public long DurationMs { get; set; }

    /// <summary>Nút «Sửa ngày hệ thống» mở được (N hợp lệ, không vướng Chặn — R-11-05-30).</summary>
    public bool CanSetDate { get; set; }

    /// <summary>Câu của dải trạng thái.</summary>
    public string? Message { get; set; }

    /// <summary>Dòng Kết quả kiểm.</summary>
    public List<NightAuditCheckRowDTO> Checks { get; set; } = [];

    /// <summary>Trang đầu Vướng.</summary>
    public List<NightAuditIssueDTO> Issues { get; set; } = [];

    /// <summary>Tổng số dòng Vướng chi tiết (sau lọc).</summary>
    public int IssueTotal { get; set; }
}
