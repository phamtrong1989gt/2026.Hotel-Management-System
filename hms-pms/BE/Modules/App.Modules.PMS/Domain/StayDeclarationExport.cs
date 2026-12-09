using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Lô xuất file khai báo lưu trú (MOD-07 · F-07-02, module #37): mỗi lô ≤ 500 hồ sơ, mỗi lần Xác nhận xuất có thể tạo nhiều lô (R-07-02-4, 19).
/// Entity THEO KHÁCH SẠN: cài <see cref="IHotelScoped"/>. Bảng KHÔNG chứa dữ liệu cá nhân; file nằm NGOÀI CSDL (kho tệp tạm), tên file không chứa dữ liệu cá nhân (R-07-02-14).
/// Cột theo <c>_architecture/sql-table/StayDeclarationExport.sql</c> (AUD2). Hồ sơ trỏ tới lô qua <see cref="StayDeclaration.LastExportId"/>; lô không trỏ ngược.
/// </summary>
public class StayDeclarationExport : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10), bất biến.</summary>
    public int HotelId { get; set; }

    /// <summary>Bộ lọc ngày đến lúc chọn hồ sơ — chỉ để truy vết (R-07-02-19).</summary>
    public DateOnly? ArrivalDateFrom { get; set; }

    /// <summary>Bộ lọc ngày đến lúc chọn hồ sơ — chỉ để truy vết.</summary>
    public DateOnly? ArrivalDateTo { get; set; }

    /// <summary>Số hồ sơ đã vào file (cột SQL <c>[RowCount]</c>).</summary>
    public int RowCount { get; set; }

    /// <summary>Số hồ sơ Lỗi trong lô.</summary>
    public int FailedCount { get; set; }

    /// <summary>Mã bộ chuyển đổi đã dùng (bộ mặc định ghi <c>DEFAULT</c>).</summary>
    [MaxLength(50)]
    public string FormatCode { get; set; } = string.Empty;

    /// <summary>Tên file <c>KhaiBaoLuuTru_&lt;HotelId&gt;_&lt;yyyyMMdd_HHmmss&gt;.&lt;đuôi&gt;</c>; trống khi chưa có file hoặc dựng lỗi.</summary>
    [MaxLength(200)]
    public string? FileName { get; set; }

    /// <summary>Hạn giữ file = lúc tạo file + <c>ExportFileRetentionHours</c> (R-07-02-15).</summary>
    public DateTime? FileExpiresAt { get; set; }

    /// <summary>Thời điểm xoá file tạm; có giá trị thì không tải được (R-07-02-16, 22).</summary>
    public DateTime? FileDeletedAt { get; set; }

    /// <summary>Kết quả lô (R-07-02-17).</summary>
    public EStayDeclarationExportResult Result { get; set; }

    /// <summary>Thông điệp lỗi — câu cố định, KHÔNG dữ liệu cá nhân (R-07-02-27).</summary>
    [MaxLength(500)]
    public string? ErrorMessage { get; set; }

    /// <summary>Thời điểm tạo lô.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người bấm Xác nhận xuất (0 = Hệ thống).</summary>
    public int CreatedUser { get; set; }
}
