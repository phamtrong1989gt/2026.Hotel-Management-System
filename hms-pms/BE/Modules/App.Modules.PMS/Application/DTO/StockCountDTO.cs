using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng danh sách phiếu kiểm kê (M1 — R-12-04-44; M4 — R-12-06-31). <c>*UserObject</c> gắn bằng <c>IUserMappingService</c>.</summary>
public class StockCountDTO
{
    /// <summary>Số phiếu.</summary>
    public int Id { get; set; }

    /// <summary>Ngày đếm (ngày hệ thống lúc lập).</summary>
    public DateTime CountDate { get; set; }

    /// <summary>Kho của phiếu.</summary>
    public int WarehouseId { get; set; }

    /// <summary>Tên kho.</summary>
    public string WarehouseName { get; set; } = string.Empty;

    /// <summary>Kho còn Sử dụng.</summary>
    public bool WarehouseActive { get; set; }

    /// <summary>Trạng thái phiếu.</summary>
    public EStockCountStatus Status { get; set; }

    /// <summary>Lý do kiểm kê.</summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>Số dòng.</summary>
    public int LineCount { get; set; }

    /// <summary>Số dòng lệch (dòng có số đếm khác tồn lúc bắt đầu đếm — UI-12-04-7); null với phiếu Nháp (đếm mù — DEV CHỐT 1, A-132).</summary>
    public int? DiffLineCount { get; set; }

    /// <summary>Ngày đếm nhỏ hơn ngày hệ thống (pill «Quá ngày» — UI-12-06-10).</summary>
    public bool IsOverdue { get; set; }

    /// <summary>Ngưỡng CF-21 lúc gửi duyệt.</summary>
    public decimal? ThresholdAtSubmit { get; set; }

    /// <summary>Thời điểm lập.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người lập.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Người lập (tên hiển thị).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Người gửi duyệt.</summary>
    public int? SubmittedUser { get; set; }

    /// <summary>Người gửi duyệt (tên hiển thị).</summary>
    public MinApplicationUserDTO? SubmittedUserObject { get; set; }

    /// <summary>Thời điểm gửi duyệt.</summary>
    public DateTime? SubmittedDate { get; set; }

    /// <summary>Người duyệt hoặc từ chối.</summary>
    public int? ResolvedUser { get; set; }

    /// <summary>Người duyệt hoặc từ chối (tên hiển thị).</summary>
    public MinApplicationUserDTO? ResolvedUserObject { get; set; }

    /// <summary>Thời điểm duyệt hoặc từ chối.</summary>
    public DateTime? ResolvedDate { get; set; }

    /// <summary>Ghi chú duyệt hoặc lý do từ chối.</summary>
    public string? ResolveNote { get; set; }

    /// <summary>Mốc sửa gần nhất — client gửi lại làm <c>ExpectedUpdatedDate</c>.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }
}
