namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Kết quả lệnh lập / huỷ phiếu nhập kho (POST Create / Cancel): <see cref="Receipt"/> = phiếu vừa ghi / huỷ (hoặc phiếu của lần đầu khi gửi lại cùng <c>RequestId</c>); <see cref="ResultCode"/> ∈ «OK» · «ERR-DUP» · «ERR-STATE» · «ERR-DAY» · «ERR-BUSY» · «ERR-INPUT» · «NO_SYSTEM_DATE».
/// CHỈ «OK» được lưu theo <c>RequestId</c>; mọi từ chối khác (kể cả <c>ERR-STATE</c>) KHÔNG lưu (R-12-03-15).
/// </summary>
public class StockReceiptSaveResultDTO : ICommandRequestResult
{
    /// <summary>Phiếu đã ghi / huỷ; trống khi lỗi.</summary>
    public StockReceiptDTO? Receipt { get; set; }

    /// <summary><c>true</c> khi đây là kết quả CŨ của cùng <c>RequestId</c> — KHÔNG ghi lần hai.</summary>
    public bool IsDuplicate { get; set; }

    /// <summary>Mã kết quả.</summary>
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;

    /// <summary>Ngày hệ thống mới khi trả <c>ERR-DAY</c> (R-12-03-12).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Các sản phẩm còn tồn nhỏ hơn 0 sau lệnh (đúng số EV-13 đã phát); rỗng thường.</summary>
    public List<StockReceiptNegativeProductDTO> NegativeProducts { get; set; } = [];
}
