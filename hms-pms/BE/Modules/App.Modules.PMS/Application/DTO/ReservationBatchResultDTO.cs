using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Bảng kết quả của MỘT lần chạy / Thử lại / Tiếp tục (có thể gộp nhiều lô con của lần nhập — R-06-13-21) + tổng theo kết quả (R-06-11-28).</summary>
public class ReservationBatchResultDTO : ICommandRequestResult
{
    /// <summary>Các lô (một, hoặc nhiều lô con của lần nhập).</summary>
    public List<int> BatchIds { get; set; } = [];

    /// <summary>Loại thao tác.</summary>
    public EReservationBatchOperation OperationType { get; set; }

    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Trạng thái lô (lô cuối khi gộp; Dừng do ERR-DAY nếu có lô dừng).</summary>
    public EBatchStatus Status { get; set; }

    /// <summary>Ngày hệ thống của lô (<c>ExpectedDate</c>).</summary>
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Ngày hệ thống hiện tại (khi lô dừng do ERR-DAY — hiện ngày cũ và mới để xác nhận).</summary>
    public DateTime? CurrentSystemDate { get; set; }

    /// <summary>Số dòng Đã xử lý.</summary>
    public int Processed { get; set; }

    /// <summary>Số dòng Bỏ qua (KHÔNG gồm HOLD).</summary>
    public int Skipped { get; set; }

    /// <summary>Số dòng Chờ quyết định (HOLD).</summary>
    public int Held { get; set; }

    /// <summary>Số dòng Lỗi.</summary>
    public int Errors { get; set; }

    /// <summary>Số dòng Chưa xử lý.</summary>
    public int NotProcessed { get; set; }

    /// <summary>Lô đang được một lần chạy khác giữ (lần này không ghi thêm — A-129 mục 6).</summary>
    public bool RunningElsewhere { get; set; }

    /// <summary>Các dòng.</summary>
    public List<ReservationBatchItemDTO> Items { get; set; } = [];

    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;
}
