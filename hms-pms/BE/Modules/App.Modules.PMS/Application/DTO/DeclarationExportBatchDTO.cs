using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một lô xuất file khai báo (lưới «Lô đã xuất» M4, kết quả M6 — R-07-02-17, 22, 28). Không chứa dữ liệu cá nhân.</summary>
public class DeclarationExportBatchDTO
{
    /// <summary>Mã lô.</summary>
    public int Id { get; set; }

    /// <summary>Bộ lọc ngày đến (từ).</summary>
    public DateOnly? ArrivalDateFrom { get; set; }

    /// <summary>Bộ lọc ngày đến (đến).</summary>
    public DateOnly? ArrivalDateTo { get; set; }

    /// <summary>Số hồ sơ vào file.</summary>
    public int RowCount { get; set; }

    /// <summary>Số hồ sơ Lỗi.</summary>
    public int FailedCount { get; set; }

    /// <summary>Mã bộ chuyển đổi.</summary>
    public string FormatCode { get; set; } = string.Empty;

    /// <summary>Tên file.</summary>
    public string? FileName { get; set; }

    /// <summary>Hạn giữ file.</summary>
    public DateTime? FileExpiresAt { get; set; }

    /// <summary>Thời điểm xoá file.</summary>
    public DateTime? FileDeletedAt { get; set; }

    /// <summary>Kết quả lô.</summary>
    public EStayDeclarationExportResult Result { get; set; }

    /// <summary>Thông điệp lỗi (câu cố định).</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Thời điểm tạo lô.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo lô.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Tên người tạo lô (0 = Hệ thống).</summary>
    public string? CreatedUserName { get; set; }

    /// <summary>Còn tải được file (R-07-02-22).</summary>
    public bool CanDownload { get; set; }
}
