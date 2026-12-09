namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh K21 «Đảo phiếu thu công nợ» (POST Reverse — R-08-11-35…37): lý do bắt buộc 1–500, <c>ExpectedDate</c> và <c>RequestId</c> như lệnh lập phiếu.</summary>
public class ReversePartnerReceiptCommand
{
    /// <summary>Phiếu thu (Kind 0) cần đảo.</summary>
    public int? ReceiptId { get; set; }

    /// <summary>Lý do đảo (ghi vào <c>Note</c> của phiếu đảo).</summary>
    public string? Reason { get; set; }

    /// <summary>Ngày hệ thống lúc mở hộp (bắt buộc).</summary>
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Mã ý định chống gửi trùng (≤ 64).</summary>
    public string? RequestId { get; set; }
}
