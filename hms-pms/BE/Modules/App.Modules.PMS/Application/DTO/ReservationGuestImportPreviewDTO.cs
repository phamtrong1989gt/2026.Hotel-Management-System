namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả tải lên / xem trước tệp nhập khách (M06-F13-UPLOAD / PREVIEW): khoá tệp tạm, tổng theo mức, MỘT trang 100 dòng (R-06-13-29).</summary>
public class ReservationGuestImportPreviewDTO
{
    /// <summary>Khoá tệp tạm (gửi lại ở Xem trước / Áp dụng).</summary>
    public string FileKey { get; set; } = string.Empty;

    /// <summary>Số dòng dữ liệu của tệp.</summary>
    public int TotalRows { get; set; }

    /// <summary>Số dòng Hợp lệ.</summary>
    public int ValidCount { get; set; }

    /// <summary>Số dòng Cảnh báo.</summary>
    public int WarningCount { get; set; }

    /// <summary>Số dòng Lỗi.</summary>
    public int ErrorCount { get; set; }

    /// <summary>Trang hiện tại.</summary>
    public int PageIndex { get; set; } = 1;

    /// <summary>Số dòng mỗi trang (100).</summary>
    public int PageSize { get; set; }

    /// <summary>Số dòng sau lọc mức.</summary>
    public int FilteredRows { get; set; }

    /// <summary>Dòng của trang.</summary>
    public List<ReservationGuestImportRowDTO> Rows { get; set; } = [];
}
