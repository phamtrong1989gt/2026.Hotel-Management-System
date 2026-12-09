namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh gắn giao dịch vào khiếu nại (POST LinkCompensation / LinkRefund; R-13-02-22…25, R-13-03-22…25) — DÙNG CHUNG: <see cref="ExpectedTransactionId"/> là giá trị ĐANG thấy của cột đích (<c>TransactionId</c> hoặc <c>RefundTransactionId</c>).
/// Chỉ liên kết, không ghi tiền.
/// </summary>
public class LinkComplaintTransactionCommand : ComplaintStateCommand
{
    /// <summary>Giá trị cột đích giao diện đã thấy (trống, hoặc mã giao dịch đã huỷ).</summary>
    public int? ExpectedTransactionId { get; set; }

    /// <summary>Giao dịch chọn để gắn.</summary>
    public int? TransactionId { get; set; }

    /// <summary>Lý do gắn — tuỳ chọn, ≤ 500 ký tự sau khi cắt (chỉ ghi nhật ký — R-13-02-25).</summary>
    public string? Reason { get; set; }
}
