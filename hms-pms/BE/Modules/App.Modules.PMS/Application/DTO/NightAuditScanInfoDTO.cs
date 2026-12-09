namespace App.Modules.PMS.Application.DTO;

/// <summary>Đầu màn Rà soát dữ liệu (F-11-06 M1; R-11-06-5, 7, 8): ngày hệ thống, trần khoảng ngày, khoảng mặc định, danh mục bộ lọc, lượt gần nhất còn hạn.</summary>
public class NightAuditScanInfoDTO
{
    /// <summary>Khách sạn.</summary>
    public int HotelId { get; set; }

    /// <summary>Mã khách sạn.</summary>
    public string HotelCode { get; set; } = string.Empty;

    /// <summary>Tên khách sạn.</summary>
    public string HotelName { get; set; } = string.Empty;

    /// <summary>Đã có ngày hệ thống (R-11-06-7).</summary>
    public bool HasBusinessDate { get; set; }

    /// <summary>Ngày hệ thống.</summary>
    public DateTime? BusinessDate { get; set; }

    /// <summary>Số ngày tối đa của khoảng (min(CF-32 hoặc 31, 31) — A-135).</summary>
    public int MaxDays { get; set; }

    /// <summary>Từ ngày mặc định (R-11-06-5).</summary>
    public DateTime? DefaultFromDate { get; set; }

    /// <summary>Đến ngày mặc định (= ngày hệ thống).</summary>
    public DateTime? DefaultToDate { get; set; }

    /// <summary>Module có kiểm rà soát được.</summary>
    public List<string> Modules { get; set; } = [];

    /// <summary>Mã kiểm chọn được.</summary>
    public List<NightAuditScanCheckOptionDTO> Checks { get; set; } = [];

    /// <summary>Lượt gần nhất còn hạn của chính người dùng ở khách sạn (trống nếu không).</summary>
    public string? LatestScanRunId { get; set; }

    /// <summary>Câu thông báo (vd khách sạn chưa có ngày hệ thống).</summary>
    public string? Message { get; set; }
}
