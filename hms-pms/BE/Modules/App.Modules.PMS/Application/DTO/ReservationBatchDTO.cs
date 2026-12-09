using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>MỘT lô ở tab «Nhật ký thao tác hàng loạt» của đơn (R-06-11-39).</summary>
public class ReservationBatchDTO
{
    /// <summary>Lô.</summary>
    public int BatchId { get; set; }

    /// <summary>Loại thao tác.</summary>
    public EReservationBatchOperation OperationType { get; set; }

    /// <summary>Trạng thái lô.</summary>
    public EBatchStatus Status { get; set; }

    /// <summary>Ngày hệ thống của lô.</summary>
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Lúc xác nhận.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người xác nhận.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Tên người xác nhận (đọc qua lõi).</summary>
    public string? CreatedUserName { get; set; }

    /// <summary>Lần đổi gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Số dòng.</summary>
    public int Total { get; set; }

    /// <summary>Số dòng Đã xử lý.</summary>
    public int Processed { get; set; }

    /// <summary>Số dòng Lỗi.</summary>
    public int Errors { get; set; }
}
