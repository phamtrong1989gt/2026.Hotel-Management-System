using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng Điều chỉnh kiểm kê theo (Người lập, Người duyệt, Tuần) — R-15-12-24…26.</summary>
public class OperationsReportInternalStockRowDTO
{
    /// <summary>Người lập phiếu («-» khi không nối được phiếu) hoặc «Tổng».</summary>
    public string? Label { get; set; }

    /// <summary>Người lập phiếu (0 khi không nối được).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Tên người lập (lõi).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Người duyệt.</summary>
    public int? ResolvedUser { get; set; }

    /// <summary>Tên người duyệt («-» khi không có).</summary>
    public string ResolvedUserName { get; set; } = "-";

    /// <summary>Thứ Hai của tuần.</summary>
    public DateTime? WeekStart { get; set; }

    /// <summary>Số dòng giảm tồn.</summary>
    public int DecreaseCount { get; set; }

    /// <summary>Giá trị giảm tồn.</summary>
    public decimal DecreaseValue { get; set; }

    /// <summary>Số dòng tăng tồn.</summary>
    public int IncreaseCount { get; set; }

    /// <summary>Giá trị tăng tồn.</summary>
    public decimal IncreaseValue { get; set; }
}
