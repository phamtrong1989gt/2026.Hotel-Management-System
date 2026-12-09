namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh gỡ gắn giao dịch khỏi khiếu nại (POST UnlinkCompensation / UnlinkRefund; R-13-02-26 / 27, R-13-03-26 / 27) — DÙNG CHUNG: <see cref="ExpectedTransactionId"/> là mã ĐANG gắn ở cột đích. Giao dịch vẫn còn ở Folio.
/// </summary>
public class UnlinkComplaintTransactionCommand : ComplaintStateCommand
{
    /// <summary>Mã đang gắn giao diện đã thấy.</summary>
    public int? ExpectedTransactionId { get; set; }

    /// <summary>Lý do gỡ gắn — BẮT BUỘC 1–500 ký tự sau khi cắt (chỉ ghi nhật ký).</summary>
    public string? Reason { get; set; }
}
