namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Kết quả lệnh chuyển kho (POST CreateStockTransfer): <see cref="Transfer"/> = phiếu vừa ghi (hoặc phiếu của lần đầu khi gửi lại cùng <c>RequestId</c>); <see cref="ResultCode"/> ∈ «OK» · «ERR-DUP» · «ERR-STATE» ·
/// «ERR-DAY» · «ERR-BUSY» · «ERR-INPUT» · «NO_SYSTEM_DATE». Chỉ «OK» và «ERR-STATE» được lưu theo <c>RequestId</c> (R-12-07-19).
/// </summary>
public class StockTransferSaveResultDTO : ICommandRequestResult
{
    /// <summary>Phiếu đã ghi; trống khi lỗi.</summary>
    public StockTransferDTO? Transfer { get; set; }

    /// <summary>Tên đơn vị tính của sản phẩm (cho thông báo thành công).</summary>
    public string UnitName { get; set; } = string.Empty;

    /// <summary><c>true</c> khi đây là kết quả CŨ của cùng <c>RequestId</c> — KHÔNG ghi lần hai.</summary>
    public bool IsDuplicate { get; set; }

    /// <summary>Mã kết quả.</summary>
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;

    /// <summary>Tồn kho nguồn hiện tại khi trả <c>ERR-STATE</c> ở lần đầu (R-12-07-18); trống khi phát lại (giao diện đọc lại tồn).</summary>
    public decimal? CurrentSourceStock { get; set; }

    /// <summary>Ngày hệ thống mới khi trả <c>ERR-DAY</c> (R-12-07-16).</summary>
    public DateTime? SystemDate { get; set; }
}
