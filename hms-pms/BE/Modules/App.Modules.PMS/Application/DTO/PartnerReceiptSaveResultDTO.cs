namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Kết quả MỘT lệnh ghi (K20 lập phiếu · K21 đảo phiếu): <c>ResultCode</c> = <c>OK</c> / <c>ERR-DUP</c> / <c>ERR-STATE</c> / mã từ chối riêng (R-08-11-32).
/// Lưu theo <c>RequestId</c> ở <c>CommandRequest.ResultJson</c> nên chỉ chứa Id + số nghiệp vụ, không dữ liệu cá nhân (R-08-11-51).
/// </summary>
public class PartnerReceiptSaveResultDTO : ICommandRequestResult
{
    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = string.Empty;

    /// <summary>Số phiếu vừa ghi (phiếu thu hoặc phiếu đảo).</summary>
    public int ReceiptId { get; set; }

    /// <summary>Đối tác của phiếu.</summary>
    public int PartnerId { get; set; }

    /// <summary>Số tiền phiếu.</summary>
    public decimal Amount { get; set; }

    /// <summary>Tổng phân bổ của phiếu thu (0 ở phiếu đảo).</summary>
    public decimal AllocatedAmount { get; set; }

    /// <summary>Công nợ còn lại sau lệnh (tính dưới khoá).</summary>
    public decimal DebtAfter { get; set; }
}
